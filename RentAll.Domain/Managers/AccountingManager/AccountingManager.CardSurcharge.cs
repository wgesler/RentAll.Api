using RentAll.Domain.Enums;
using RentAll.Domain.Helpers;
using RentAll.Domain.Models;

namespace RentAll.Domain.Managers;

public partial class AccountingManager
{
    // The surcharge line added when an invoice is created (the tenant's default card type). Charging a card replaces it.
    private const string CreditCardSurchargeDescription = "Credit Card Surcharge Fee";

    #region Card Surcharge
    /// <summary>
    /// The surcharge percentage for a new invoice on a Credit Card reservation: the tenant's default card type, or none
    /// when the tenant has no card yet (the charge adds it then).
    /// </summary>
    private async Task<decimal> GetCreditCardSurchargePercentageAsync(Reservation reservation)
    {
        if (!BillingMethodHelper.IsCreditCard(reservation.BillingMethod))
            return 0;

        var cardType = await ResolveDefaultCardTypeAsync(reservation);
        if (cardType == null)
            return 0;

        var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(reservation.OrganizationId, reservation.OfficeId);
        return accountingOffice?.GetCreditCardFeePercentage(cardType.Value) ?? 0;
    }

    // The card type of the reservation's first contact's default card.
    private async Task<CardType?> ResolveDefaultCardTypeAsync(Reservation reservation)
    {
        var contactId = reservation.ContactIds.FirstOrDefault(id => id != Guid.Empty);
        if (contactId == Guid.Empty)
            return null;

        var contact = await _contactRepository.GetContactByIdsAsync(contactId, reservation.OrganizationId);
        if (contact?.ContactCardId is not > 0)
            return null;

        var card = await _contactRepository.GetContactCardByIdAsync(contact.ContactCardId.Value, contact.OrganizationId, contact.OfficeId);
        // A card with its surcharge turned off gets no estimate either.
        return card == null || card.DisableSurcharge ? null : (CardType)card.CardTypeId;
    }

    /// <summary>
    /// Splits a card charge across the reservation's unpaid invoices, oldest first, with the card type's surcharge on
    /// each invoice's share. Reads only: nothing changes until <see cref="ApplyCardSurchargePlanAsync"/>.
    /// An invoice's creation-time surcharge doesn't count toward what it owes, because the charge replaces it.
    /// </summary>
    /// <param name="payerContactId">A Tenant Incidentals tenant paying their own invoices; null: the reservation's contact (company invoices).</param>
    public async Task<CardSurchargePlan> PlanCardSurchargeAsync(Reservation reservation, decimal amount, CardType cardType, bool disableSurcharge = false, Guid? payerContactId = null, IReadOnlyCollection<Guid>? onlyInvoiceIds = null)
    {
        var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(reservation.OrganizationId, reservation.OfficeId);
        // Checked first: a card with its surcharge turned off is never surcharged.
        var plan = new CardSurchargePlan { SurchargePercent = disableSurcharge ? 0 : accountingOffice?.GetCreditCardFeePercentage(cardType) ?? 0 };

        var invoices = await _accountingRepository.GetInvoicesAsync(new InvoiceGetCriteria
        {
            OrganizationId = reservation.OrganizationId,
            OfficeIds = reservation.OfficeId.ToString(),
            ReservationId = reservation.ReservationId,
            IsActive = true,
            IncludeInactive = false,
            IncludePaid = false
        });

        var remaining = amount;
        // Staff picked the invoices to pay: only those (still oldest first).
        foreach (var listed in invoices.Where(invoice => IsInvoiceForPayer(invoice, reservation, payerContactId) && (onlyInvoiceIds == null || onlyInvoiceIds.Count == 0 || onlyInvoiceIds.Contains(invoice.InvoiceId))).OrderBy(invoice => invoice.InvoiceDate).ThenBy(invoice => invoice.InvoiceCode, StringComparer.OrdinalIgnoreCase))
        {
            if (remaining <= 0)
                break;

            var invoice = await _accountingRepository.GetInvoiceByIdAsync(listed.InvoiceId, reservation.OrganizationId);
            if (invoice == null)
                continue;

            var owed = invoice.TotalAmount - invoice.PaidAmount - CreationSurchargeLines(invoice).Sum(line => line.Amount);
            if (owed <= 0)
                continue;

            var share = Math.Min(remaining, owed);
            plan.Items.Add(new CardSurchargePlanItem
            {
                InvoiceId = invoice.InvoiceId,
                InvoiceCode = invoice.InvoiceCode,
                ChargeAmount = share,
                SurchargeAmount = Math.Round(share * plan.SurchargePercent / 100m, 2, MidpointRounding.AwayFromZero)
            });
            remaining -= share;
        }

        if (plan.SurchargeAmount != 0)
        {
            // Checked before the card is charged: a surcharge line can't be saved without its cost code.
            plan.SurchargeCostCodeId = await GetCreditCardSurchargeCostCodeIdAsync(reservation.OrganizationId, reservation.OfficeId)
                ?? throw new InvalidOperationException("This office charges a credit card surcharge but has no Credit Card Surcharge cost code set on the office. Set it before charging the card.");
        }
        return plan;
    }

    /// <summary>
    /// After the card is approved for the plan's total: on each invoice in the plan, the creation-time surcharge line is
    /// removed and a surcharge line for this charge (the card actually charged) is added. The invoice total follows.
    /// </summary>
    public async Task ApplyCardSurchargePlanAsync(Reservation reservation, CardSurchargePlan plan, string cardLabel, Guid currentUser)
    {
        var costCodeById = await LoadCostCodeByOfficeIdAsync(reservation.OrganizationId, reservation.OfficeId);
        var surchargeCostCodeId = plan.SurchargeCostCodeId > 0
            ? plan.SurchargeCostCodeId
            : await GetCreditCardSurchargeCostCodeIdAsync(reservation.OrganizationId, reservation.OfficeId) ?? 0;
        var today = DateOnly.FromDateTime(DateTime.Today);

        foreach (var item in plan.Items)
        {
            var invoice = await _accountingRepository.GetInvoiceByIdAsync(item.InvoiceId, reservation.OrganizationId);
            if (invoice == null)
                continue;

            var removed = CreationSurchargeLines(invoice).ToList();
            if (removed.Count == 0 && item.SurchargeAmount == 0)
                continue;

            foreach (var line in removed)
                invoice.LedgerLines.Remove(line);

            if (item.SurchargeAmount != 0)
            {
                var surchargeLine = new LedgerLine
                {
                    InvoiceId = invoice.InvoiceId,
                    ReservationId = reservation.ReservationId,
                    CostCodeId = surchargeCostCodeId,
                    Amount = item.SurchargeAmount,
                    Quantity = 1,
                    Unit = LedgerLineUnit.None,
                    Rate = item.SurchargeAmount,
                    Description = $"{CreditCardSurchargeDescription} ({plan.SurchargePercent:0.##}% {cardLabel})".Trim(),
                    LedgerLineDate = today,
                    CreatedBy = currentUser,
                    ModifiedBy = currentUser
                };
                ApplyTransactionTypeFromCostCode(surchargeLine, costCodeById);
                invoice.LedgerLines.Add(surchargeLine);
            }

            // Charges first (the new surcharge after them), then payment lines; renumbered 1..n.
            // Saving moves renumbered lines through temporary numbers, so the shift can't collide.
            var orderedLines = invoice.LedgerLines
                .OrderBy(line => line.PaymentId is { } paymentId && paymentId != Guid.Empty ? 1 : 0)
                .ThenBy(line => line.LedgerLineId == Guid.Empty ? int.MaxValue : line.LineNumber)
                .ToList();
            for (var index = 0; index < orderedLines.Count; index++)
                orderedLines[index].LineNumber = index + 1;
            invoice.LedgerLines = orderedLines;

            invoice.TotalAmount = invoice.TotalAmount - removed.Sum(line => line.Amount) + item.SurchargeAmount;
            invoice.ModifiedBy = currentUser;
            await UpdateInvoiceAsync(invoice);
        }
    }

    /// <summary>The office's Credit Card Surcharge cost code (Office.CreditCardSurchargeCcId), when set and active.</summary>
    private async Task<int?> GetCreditCardSurchargeCostCodeIdAsync(Guid organizationId, int officeId)
    {
        var office = await _organizationRepository.GetOfficeByIdAsync(officeId, organizationId);
        if (office?.CreditCardSurchargeCcId is not > 0)
            return null;

        var costCodeById = await LoadCostCodeByOfficeIdAsync(organizationId, officeId);
        return costCodeById.TryGetValue(office.CreditCardSurchargeCcId.Value, out var costCode) && costCode.IsActive
            ? costCode.CostCodeId
            : null;
    }

    // The surcharge line added when the invoice was created (exact description, not paid by a payment line).
    private static IEnumerable<LedgerLine> CreationSurchargeLines(Invoice invoice)
        => invoice.LedgerLines.Where(line => line.PaymentId == null
            && string.Equals(line.Description.Trim(), CreditCardSurchargeDescription, StringComparison.OrdinalIgnoreCase));
    #endregion

    /// <summary>
    /// Tenant Incidentals: a tenant's payment only pays the tenant's invoices; the reservation contact's payment only pays
    /// the company's (never a tenant invoice).
    /// </summary>
    public static bool IsInvoiceForPayer(Invoice invoice, Reservation reservation, Guid? payerContactId)
        => payerContactId is { } payerId && payerId != Guid.Empty
            ? invoice.ContactId == payerId
            : !TenantIncidentalsInvoiceRule.IsTenantInvoice(invoice, reservation);
}
