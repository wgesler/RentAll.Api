using Microsoft.Extensions.Logging;
using RentAll.Domain.Enums;
using RentAll.Domain.Models;
using RentAll.Domain.Models.PaymentGateways;

namespace RentAll.Domain.Managers;

public partial class PaymentGatewayManager
{
    #region Charge On File
    /// <summary>
    /// Charges a saved card for the amount entered plus that card type's surcharge. The charge is split across the
    /// reservation's unpaid invoices oldest first; once approved, each invoice's creation-time surcharge is replaced with
    /// this card's surcharge on its share, and the payment is applied.
    /// </summary>
    public async Task<PaymentGatewayChargeOutcome> ChargeCardOnFileAsync(Organization organization, Reservation reservation, ContactCard card, decimal amount, IReadOnlyCollection<Guid>? invoiceIds, Guid? payerContactId, Guid currentUser, CancellationToken cancellationToken = default)
    {
        var cardLabel = CardLabel(card);

        // Check everything needed to record the payment before charging, so a card is never
        // charged for money that can't be applied.
        if (await ResolveCreditCardPaymentCostCodeAsync(reservation.OrganizationId, reservation.OfficeId) == null)
            return PaymentGatewayChargeOutcome.Error("This office has no active Payment cost code for credit cards. Please contact your administrator.");
        var plan = await _accountingManager.PlanCardSurchargeAsync(reservation, amount, (CardType)card.CardTypeId, card.DisableSurcharge, payerContactId, invoiceIds);
        if (plan.Items.Count == 0)
            return PaymentGatewayChargeOutcome.Error("This reservation has no unpaid invoices to apply the charge to.");

        var office = await _organizationRepository.GetOfficeByIdAsync(reservation.OfficeId, organization.OrganizationId);
        var referenceNo = (office?.UseExternalRefNo == true ? reservation.ExternalRefNo : reservation.ReservationCode)?.Trim();
        var total = plan.TotalAmount;

        var gateway = await _paymentGatewayProvider.GetForOfficeAsync(organization.OrganizationId, reservation.OfficeId);
        var result = await gateway.ChargeSavedCardAsync(organization, reservation.OfficeId, new PaymentGatewayCardCharge
        {
            CardId = card.NumberConsentId!.Value,
            Amount = total,
            ServiceDescription = $"Reservation {referenceNo ?? reservation.ReservationCode}",
            ClientRefId = referenceNo ?? reservation.ReservationCode,
            ReferenceGuid = reservation.ReservationId.ToString(),
            User = currentUser.ToString()
        }, cancellationToken);

        var outcome = new PaymentGatewayChargeOutcome { Result = result, RequestedAmount = total, Label = cardLabel, Plan = plan };

        if (!result.Approved)
        {
            _logger.LogError("[Number ChargeDeclined] ReservationId={ReservationId} ContactCardId={ContactCardId} ConsentID={ConsentId} Amount={Amount} TxID={TxId} ErrCode={ErrCode} Message={Message}",
                reservation.ReservationId, card.ContactCardId, card.NumberConsentId, total, result.TxId, result.ErrCode, result.Message);
            // A decline is a normal answer, not a failed request: the dialog shows Number's code and message.
            return outcome;
        }

        // Number says the approved amount can differ from the requested one; trust what it approved.
        var approved = result.ApprovedTotal > 0 ? result.ApprovedTotal
            : result.AuthorizedAmount > 0 ? result.AuthorizedAmount
            : result.IsPartialApproval ? 0 : total;
        outcome.ApprovedAmount = approved;
        if (approved <= 0)
        {
            _logger.LogError("[Number ChargeNotRecorded] ReservationId={ReservationId} TxID={TxId} Reason=ApprovedAmountUnclear", reservation.ReservationId, result.TxId);
            outcome.Message = $"Number approved transaction {result.TxId} but did not report the approved amount. Record the payment by hand.";
            return outcome;
        }

        var isPartialApproval = result.IsPartialApproval || approved < total;
        Payment? payment = null;
        string? note = null;
        // The card is already charged here: a failure from now on must still report the approval, never "not completed".
        try
        {
            if (!isPartialApproval)
            {
                // Approved in full: put this card's surcharge on each invoice, then apply the payment to match exactly.
                await _accountingManager.ApplyCardSurchargePlanAsync(reservation, plan, cardLabel, currentUser);
                var allocations = plan.Items
                    .Select(item => new PaymentInvoiceAllocation { InvoiceId = item.InvoiceId, Amount = item.ChargeAmount + item.SurchargeAmount, Description = $"Number card on file charge {cardLabel} (TxID {result.TxId})" })
                    .ToList();
                payment = await RecordPaymentAsync(reservation, new PaymentGatewayPaymentToRecord(
                    result.TxId, approved, total, false, cardLabel, result.TxnCode,
                    "Number card on file charge", currentUser), payerContactId, allocations);
            }
            else
            {
                // Partly approved: the invoices keep their surcharges; the payment is applied oldest first.
                payment = await RecordPaymentAsync(reservation, new PaymentGatewayPaymentToRecord(
                    result.TxId, approved, total, true, cardLabel, result.TxnCode,
                    "Number card on file charge", currentUser), payerContactId, onlyInvoiceIds: invoiceIds);
                note = $"Number approved {approved:0.00} of {total:0.00}. The invoices' surcharges were not changed; adjust them by hand if needed.";
            }
        }
        catch (Exception recordEx)
        {
            _logger.LogError(recordEx, "[Number ChargeNotRecorded] ReservationId={ReservationId} TxID={TxId} Approved={Approved} Reason={Reason}",
                reservation.ReservationId, result.TxId, approved, recordEx.Message);
            payment = null;
            note = $"Number approved transaction {result.TxId} for {approved:0.00}, but the payment could not be recorded. Please record it by hand.";
        }

        outcome.Payment = payment;
        outcome.Message = payment == null ? (note ?? $"Number approved transaction {result.TxId} for {approved:0.00}, but the payment could not be recorded. Please record it by hand.") : note;

        _logger.LogError("[Number CardCharged] ReservationId={ReservationId} TxID={TxId} ContactCardId={ContactCardId} Charges={Charges} Surcharge={Surcharge} Requested={Requested} Approved={Approved} PaymentId={PaymentId}",
            reservation.ReservationId, result.TxId, card.ContactCardId, plan.ChargeAmount, plan.SurchargeAmount, total, approved, payment?.PaymentId);
        return outcome;
    }

    /// <summary>
    /// ACH Debit: debits a saved bank account for an amount staff enter, and applies it to the reservation's unpaid
    /// invoices oldest first as an ACH payment.
    /// </summary>
    public async Task<PaymentGatewayChargeOutcome> ChargeBankOnFileAsync(Organization organization, Reservation reservation, long bankId, string? bankLabel, decimal amount, IReadOnlyCollection<Guid>? invoiceIds, Guid? payerContactId, Guid currentUser, CancellationToken cancellationToken = default)
    {
        // Check everything needed to record the payment before debiting, so an account is never debited for
        // money that can't be applied.
        if (await ResolveAchPaymentCostCodeAsync(reservation.OrganizationId, reservation.OfficeId) == null)
            return PaymentGatewayChargeOutcome.Error("This office has no active Payment cost code for ACH. Please contact your administrator.");
        if ((await GetUnpaidInvoiceIdsAsync(reservation, payerContactId, invoiceIds)).Count == 0)
            return PaymentGatewayChargeOutcome.Error("This reservation has no unpaid invoices to apply the debit to.");

        var gateway = await _paymentGatewayProvider.GetForOfficeAsync(organization.OrganizationId, reservation.OfficeId);
        var result = await gateway.ChargeSavedBankAsync(organization, reservation.OfficeId, bankId, amount, cancellationToken);

        var outcome = new PaymentGatewayChargeOutcome { Result = result, RequestedAmount = amount, Label = bankLabel };

        if (!result.Approved)
        {
            _logger.LogError("[Number BankChargeDeclined] ReservationId={ReservationId} ConsentID={ConsentId} Amount={Amount} TxID={TxId} ErrCode={ErrCode} Message={Message}",
                reservation.ReservationId, bankId, amount, result.TxId, result.ErrCode, result.Message);
            // A decline is a normal answer, not a failed request: the dialog shows Number's code and message.
            return outcome;
        }

        var payment = await RecordPaymentAsync(reservation, new PaymentGatewayPaymentToRecord(
            result.TxId, amount, amount, false, bankLabel, result.TxnCode,
            "Number ACH debit", currentUser, PaymentType.Ach), payerContactId, onlyInvoiceIds: invoiceIds);
        outcome.ApprovedAmount = amount;
        outcome.Payment = payment;
        outcome.Message = payment == null ? $"Number accepted ACH debit {result.TxId} for {amount:0.00}, but the payment could not be recorded. Record it by hand." : null;

        _logger.LogError("[Number BankAccountCharged] ReservationId={ReservationId} TxID={TxId} Amount={Amount} PaymentId={PaymentId}",
            reservation.ReservationId, result.TxId, amount, payment?.PaymentId);
        return outcome;
    }

    public static string CardLabel(ContactCard card)
        => string.IsNullOrWhiteSpace(card.LastFour) ? ((CardType)card.CardTypeId).ToString() : $"{(CardType)card.CardTypeId} ending {card.LastFour}";
    #endregion

    #region Record Payment
    /// <summary>
    /// Applies an approved gateway charge (card or ACH) to the reservation's unpaid invoices, oldest first,
    /// the same way the invoice list's Apply Payment does. Returns null when it was already recorded
    /// or can't be applied.
    /// </summary>
    private async Task<Payment?> RecordPaymentAsync(Reservation reservation, PaymentGatewayPaymentToRecord toRecord, Guid? payerContactId, IReadOnlyList<PaymentInvoiceAllocation>? allocations = null, IReadOnlyCollection<Guid>? onlyInvoiceIds = null)
    {
        if (toRecord.TxId > int.MaxValue)
        {
            _logger.LogError("[Number PaymentNotRecorded] TxID={TxId} Reason=TxIdTooLarge", toRecord.TxId);
            return null;
        }
        var numberTxId = (int)toRecord.TxId;
        var officeAccess = reservation.OfficeId.ToString();

        // Never record the same Number transaction twice.
        var existing = await _accountingRepository.GetPaymentsByOfficeIdsAsync(reservation.OrganizationId, officeAccess, (int)PaymentKind.Invoice);
        var duplicate = existing.FirstOrDefault(p => p.NumberTxId == numberTxId);
        if (duplicate != null)
        {
            _logger.LogInformation("[Number PaymentAlreadyRecorded] TxID={TxId} PaymentId={PaymentId}", numberTxId, duplicate.PaymentId);
            return null;
        }

        var costCode = toRecord.PaymentType == PaymentType.Ach
            ? await ResolveAchPaymentCostCodeAsync(reservation.OrganizationId, reservation.OfficeId)
            : await ResolveCreditCardPaymentCostCodeAsync(reservation.OrganizationId, reservation.OfficeId);
        if (costCode == null)
        {
            _logger.LogError("[Number PaymentNotRecorded] TxID={TxId} ReservationId={ReservationId} Reason=NoPaymentCostCode PaymentType={PaymentType}", numberTxId, reservation.ReservationId, toRecord.PaymentType);
            return null;
        }

        var invoiceIds = await GetUnpaidInvoiceIdsAsync(reservation, payerContactId, onlyInvoiceIds);
        if (invoiceIds.Count == 0)
        {
            _logger.LogError("[Number PaymentNotRecorded] TxID={TxId} ReservationId={ReservationId} Amount={Amount} Reason=NoUnpaidInvoices", numberTxId, reservation.ReservationId, toRecord.ApprovedAmount);
            return null;
        }

        var cardText = string.IsNullOrWhiteSpace(toRecord.CardLabel) ? string.Empty : $" {toRecord.CardLabel}";
        var partialNote = toRecord.IsPartialApproval ? $", partial approval of {toRecord.RequestedAmount:0.00} requested" : string.Empty;
        var payment = new Payment
        {
            OrganizationId = reservation.OrganizationId,
            OfficeId = reservation.OfficeId,
            PaymentDate = DateOnly.FromDateTime(DateTime.Today),
            Amount = toRecord.ApprovedAmount,
            CostCodeId = costCode.CostCodeId,
            Description = $"{toRecord.DescriptionPrefix}{cardText} (TxID {numberTxId}{partialNote})",
            PaymentKindId = (int)PaymentKind.Invoice,
            PaymentTypeId = (int)toRecord.PaymentType,
            NumberTxId = numberTxId,
            NumberTxnCode = toRecord.TxnCode,
            IsActive = true,
            CreatedBy = toRecord.CreatedBy
        };

        // Exact per-invoice amounts when the caller split the charge (card surcharges); otherwise oldest first.
        return allocations is { Count: > 0 }
            ? await _accountingManager.ApplyInvoicePaymentAsync(payment, null, allocations, officeAccess, toRecord.CreatedBy)
            : await _accountingManager.ApplyInvoicePaymentAsync(payment, invoiceIds, null, officeAccess, toRecord.CreatedBy);
    }

    /// <summary>Tenant Incidentals: a tenant's payment pays only their invoices; the reservation contact's (payerContactId null) only the company's.</summary>
    private async Task<List<Guid>> GetUnpaidInvoiceIdsAsync(Reservation reservation, Guid? payerContactId, IReadOnlyCollection<Guid>? onlyInvoiceIds = null)
    {
        var invoices = await _accountingRepository.GetInvoicesAsync(new InvoiceGetCriteria
        {
            OrganizationId = reservation.OrganizationId,
            OfficeIds = reservation.OfficeId.ToString(),
            ReservationId = reservation.ReservationId,
            IsActive = true,
            IncludeInactive = false,
            IncludePaid = false
        });
        return invoices
            .Where(invoice => AccountingManager.IsInvoiceForPayer(invoice, reservation, payerContactId))
            .Where(invoice => onlyInvoiceIds == null || onlyInvoiceIds.Count == 0 || onlyInvoiceIds.Contains(invoice.InvoiceId))
            .Select(invoice => invoice.InvoiceId)
            .ToList();
    }

    // The invoice list offers the office's active Payment cost codes; this picks the credit card one.
    private async Task<CostCode?> ResolveCreditCardPaymentCostCodeAsync(Guid organizationId, int officeId)
    {
        var paymentCodes = (await _accountingRepository.GetCostCodesByOfficeIdAsync(organizationId, officeId))
            .Where(code => code.IsActive && code.TransactionType == TransactionType.Payment)
            .Where(code => !code.Description.Contains("Refund", StringComparison.OrdinalIgnoreCase))
            .OrderBy(code => code.CostCodeId)
            .ToList();

        return paymentCodes.FirstOrDefault(code => code.Description.Contains("Credit Card", StringComparison.OrdinalIgnoreCase))
            ?? paymentCodes.FirstOrDefault(code => code.Description.Split(' ', '-', '/').Any(word => word.Equals("CC", StringComparison.OrdinalIgnoreCase)));
    }

    // The office's active Payment cost code for ACH (description has the word "ACH").
    private async Task<CostCode?> ResolveAchPaymentCostCodeAsync(Guid organizationId, int officeId)
    {
        return (await _accountingRepository.GetCostCodesByOfficeIdAsync(organizationId, officeId))
            .Where(code => code.IsActive && code.TransactionType == TransactionType.Payment)
            .Where(code => !code.Description.Contains("Refund", StringComparison.OrdinalIgnoreCase))
            .OrderBy(code => code.CostCodeId)
            .FirstOrDefault(code => code.Description.Split(' ', '-', '/', '(', ')').Any(word => word.Equals("ACH", StringComparison.OrdinalIgnoreCase)));
    }
    #endregion
}
