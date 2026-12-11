using Microsoft.AspNetCore.Authorization;
using RentAll.Api.Services;
using RentAll.Domain.Models.Accounting;
using System.Collections.Concurrent;

namespace RentAll.Api.Controllers;

public partial class ReservationController
{
    // One save at a time per consent: the pay-response page and Number's Silent Post can arrive together.
    private static readonly ConcurrentDictionary<long, SemaphoreSlim> NumberConsentLocks = new();

    /// <summary>
    /// Number's Silent Post (the form's PostURL): called in the background when the payer saves a card, even if they
    /// close the page before Number sends them back. Carries only the consent ID (?CID=..); the reservation is in the
    /// path. Nothing is taken on trust: the consent is confirmed with Number and must belong to this reservation.
    /// Saving twice (this and the pay-response page) is safe.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("external/number-payment/{reservationId:guid}")]
    [HttpPost("external/number-payment/{reservationId:guid}")]
    public async Task<IActionResult> ReceiveNumberCardSaved(Guid reservationId)
    {
        _logger.LogError("[Number CardSavedNotificationReceived] ReservationId={ReservationId} Method={Method} Query={Query}",
            reservationId, Request.Method, Request.QueryString.Value);

        var consentId = await ReadNumberConsentIdAsync();
        if (consentId <= 0)
        {
            _logger.LogError("[Number CardSavedNotificationInvalid] ReservationId={ReservationId} Reason=NoCID", reservationId);
            return Ok();
        }

        int? officeId = null;
        try
        {
            var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId);
            if (reservation == null)
            {
                _logger.LogError("[Number CardSavedNotificationReservationNotFound] ReservationId={ReservationId} ConsentID={ConsentId}", reservationId, consentId);
                return Ok();
            }

            officeId = reservation.OfficeId;
            SetApplicationLogContext(reservation.OrganizationId, reservation.OfficeId);
            var organization = await _organizationRepository.GetOrganizationByIdAsync(reservation.OrganizationId);
            if (organization == null)
                return Ok();

            await ReceiveNumberConsentAsync(organization, reservation, consentId);
            return Ok();
        }
        catch (Exception ex)
        {
            // An error status lets Number try again.
            LogApplicationError(ex, "ReceiveNumberCardSaved", officeId);
            return ServerError("The saved card could not be processed.");
        }
    }

    // The consent ID from the Silent Post: on the query string, or in a form body if Number posts one.
    private async Task<long> ReadNumberConsentIdAsync()
    {
        string? value = Request.Query["CID"].FirstOrDefault() ?? Request.Query["ConsentID"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(value) && Request.HasFormContentType)
        {
            var form = await Request.ReadFormAsync(HttpContext.RequestAborted);
            value = form["CID"].FirstOrDefault() ?? form["ConsentID"].FirstOrDefault();
        }
        return long.TryParse(value?.Trim(), out var consentId) ? consentId : 0;
    }

    /// <summary>
    /// Handles what the Save Card on File form returned to the pay-response page (?CID=..): confirms the annual
    /// consent with Number, saves it to the reservation and the contact's card on file, and reports what happened.
    /// </summary>
    /// <summary>reservation: the payment link's reservation, or the contact's stand-in when it has none.</summary>
    private async Task<NumberReturnResult> ProcessNumberReturnAsync(Reservation reservation, long consentId)
    {
        var reservationId = reservation.ReservationId;
        var result = new NumberReturnResult
        {
            ReservationId = reservationId,
            ConsentId = consentId,
            Query = Request.Query.ToDictionary(pair => pair.Key, pair => pair.Value.ToString())
        };

        Organization? organization = null;
        try
        {
            result.ReservationCode = reservation.ReservationCode;
            organization = await _organizationRepository.GetOrganizationByIdAsync(reservation.OrganizationId);
            if (organization == null)
            {
                result.Outcome = "Organization not found";
                return result;
            }

            IActionResult? outcome = null;
            if (consentId > 0)
                outcome = await ReceiveNumberConsentAsync(organization, reservation, consentId);
            else
                result.Outcome = "Number sent no CID";

            if (outcome != null)
                result.Outcome = outcome is ObjectResult objectResult
                    ? $"{objectResult.StatusCode ?? 200}: {objectResult.Value}"
                    : (outcome as Microsoft.AspNetCore.Mvc.Infrastructure.IStatusCodeActionResult)?.StatusCode is int status ? status.ToString() : outcome.GetType().Name;
            result.Consent = HttpContext.Items[NumberConsentItemKey] as NumberConsent;
            result.ContactCardId = HttpContext.Items[NumberCardItemKey] as int?;

            // No reservation: nothing was saved as a reservation's card.
            var saved = IsContactOnlyPayment ? null : await _reservationRepository.GetReservationByIdAsync(reservationId);
            result.ReservationConsentId = saved?.NumberConsentId;
        }
        catch (Exception ex)
        {
            // Never strand the payer on an error page.
            LogApplicationError(ex, "ReturnFromNumberForm", null);
            result.Outcome = "Error: " + ex.Message;
        }

        var website = organization?.Website?.Trim();
        if (!string.IsNullOrWhiteSpace(website))
            result.Website = website.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || website.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? website
                : "https://" + website.TrimStart('/');
        return result;
    }

    // HttpContext.Items keys: the consent and card steps record what they did so the return page can show it.
    private const string NumberConsentItemKey = "Number.Consent";
    private const string NumberCardItemKey = "Number.ContactCardId";

    private sealed class NumberReturnResult
    {
        public Guid ReservationId { get; set; }
        public string? ReservationCode { get; set; }
        /// <summary>Every query value Number put on the redirect.</summary>
        public Dictionary<string, string> Query { get; set; } = new();
        public long ConsentId { get; set; }
        public string? Outcome { get; set; }
        public NumberConsent? Consent { get; set; }
        public int? ReservationConsentId { get; set; }
        public int? ContactCardId { get; set; }
        public string? Website { get; set; }
    }

    /// <summary>Save-card form: no charge, just a saved card to keep on the reservation and its contact.</summary>
    private async Task<IActionResult> ReceiveNumberConsentAsync(Organization organization, Reservation reservation, long consentId)
    {
        var gate = NumberConsentLocks.GetOrAdd(consentId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(HttpContext.RequestAborted);
        try
        {
            return await ReceiveNumberConsentCoreAsync(organization, reservation, consentId);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<IActionResult> ReceiveNumberConsentCoreAsync(Organization organization, Reservation reservation, long consentId)
    {
        var consent = await WithNumberSessionAsync(organization, reservation.OfficeId,
            session => _numberService.GetConsentAsync(session, consentId, HttpContext.RequestAborted), HttpContext.RequestAborted);
        HttpContext.Items[NumberConsentItemKey] = consent;
        if (consent == null)
        {
            _logger.LogError("[Number PaymentNotVerified] ConsentID={ConsentId} Reason=ConsentNotFoundAtNumber", consentId);
            return BadRequest("Saved card could not be verified");
        }

        _logger.LogInformation("[Number ConsentDetail] ConsentID={ConsentId} IsEnabled={IsEnabled} RPGUID={RpGuid} CustomerRefID={CustomerRefId} CardType={CardType} LastFour={LastFour} Exp={Exp}",
            consent.Id, consent.IsEnabled, consent.RpGuid, consent.CustomerRefId, consent.CardType, consent.LastFour, consent.ExpDate);

        // Number's sample consent has a blank RPGUID, so a blank one is accepted; a different one is not.
        if (!string.IsNullOrWhiteSpace(consent.RpGuid)
            && !(Guid.TryParse(consent.RpGuid, out var consentGuid) && consentGuid == reservation.ReservationId))
        {
            _logger.LogError("[Number PaymentNotVerified] ConsentID={ConsentId} Reason=ReservationMismatch ConsentRPGUID={ConsentRpGuid} ReservationId={ReservationId}",
                consent.Id, consent.RpGuid, reservation.ReservationId);
            return BadRequest("Saved card does not match the reservation");
        }
        if (!consent.IsEnabled)
        {
            _logger.LogError("[Number ConsentDisabled] ConsentID={ConsentId} ReservationId={ReservationId}", consent.Id, reservation.ReservationId);
            return Ok();
        }

        await SaveNumberConsentAsync(reservation, consent.Id);
        await SaveNumberCardOnFileAsync(reservation, consent.Id, new NumberCardDetails(
            consent.CardType, consent.LastFour, consent.ExpDate, consent.FirstName, consent.LastName));
        return Ok();
    }

    private sealed record NumberPaymentToRecord(
        long TxId, decimal ApprovedAmount, decimal RequestedAmount, bool IsPartialApproval,
        string? CardLabel, string? TxnCode, string DescriptionPrefix, Guid CreatedBy, PaymentType PaymentType = PaymentType.CreditCard);

    private sealed record NumberCardDetails(string? CardType, string? CardNumber, string? ExpireDate, string? FirstName, string? LastName);

    /// <summary>
    /// Applies an approved Number charge (card or ACH) to the reservation's unpaid invoices, oldest first,
    /// the same way the invoice list's Apply Payment does. Returns null when it was already recorded
    /// or can't be applied.
    /// </summary>
    private async Task<Payment?> RecordNumberPaymentAsync(Reservation reservation, NumberPaymentToRecord toRecord, IReadOnlyList<PaymentInvoiceAllocation>? allocations = null, IReadOnlyCollection<Guid>? onlyInvoiceIds = null)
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

        var invoiceIds = await GetUnpaidInvoiceIdsAsync(reservation, onlyInvoiceIds);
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

    private async Task<List<Guid>> GetUnpaidInvoiceIdsAsync(Reservation reservation, IReadOnlyCollection<Guid>? onlyInvoiceIds = null)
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
        // Tenant Incidentals: a tenant's payment pays only their invoices; the reservation contact's only the company's.
        var payerContactId = PayerIsReservationContact(reservation) ? null : HttpContext.Items[PayerContactItemKey] as Guid?;
        return invoices
            .Where(invoice => RentAll.Domain.Managers.AccountingManager.IsInvoiceForPayer(invoice, reservation, payerContactId))
            .Where(invoice => onlyInvoiceIds == null || onlyInvoiceIds.Count == 0 || onlyInvoiceIds.Contains(invoice.InvoiceId))
            .Select(invoice => invoice.InvoiceId)
            .ToList();
    }

    /// <summary>The Tenant Incidentals tenant as payer for this request (validated); null when it's the reservation's contact.</summary>
    private Guid? TenantPayerContactId(Reservation reservation)
        => PayerIsReservationContact(reservation) ? null : HttpContext.Items[PayerContactItemKey] as Guid?;

    // A ConsentID means Number kept the card on file; store it so later charges can use it.
    private async Task SaveNumberConsentAsync(Reservation reservation, long consentId)
    {
        if (consentId <= 0)
            return;
        // Only the reservation's own contact's card is the reservation's card on file; a Tenant Incidentals tenant's, or a
        // card with no reservation, is saved to the contact only.
        if (!PayerIsReservationContact(reservation))
            return;
        if (consentId > int.MaxValue)
        {
            _logger.LogError("[Number ConsentNotSaved] ConsentID={ConsentId} Reason=ConsentIdTooLarge", consentId);
            return;
        }
        if (reservation.NumberConsentId == (int)consentId)
            return;

        try
        {
            reservation.NumberConsentId = (int)consentId;
            reservation.ModifiedBy = SystemUserId;
            await _reservationRepository.UpdateByIdAsync(reservation);
            _logger.LogInformation("[Number ConsentSaved] ReservationId={ReservationId} ConsentID={ConsentId}", reservation.ReservationId, consentId);
        }
        catch (Exception ex)
        {
            // The rest still runs; the card on file can be set again later.
            _logger.LogError(ex, "[Number ConsentNotSaved] ReservationId={ReservationId} ConsentID={ConsentId}", reservation.ReservationId, consentId);
        }
    }

    /// <summary>
    /// Saves the card Number kept on file as the card on file of the reservation's first contact (the payer
    /// on the payment form). Only Number's token, last four, type, name and expiration are stored.
    /// </summary>
    private async Task SaveNumberCardOnFileAsync(Reservation reservation, long consentId, NumberCardDetails card)
    {
        if (consentId <= 0 || consentId > int.MaxValue)
            return;

        try
        {
            var contact = await ResolvePayerContactAsync(reservation);
            if (contact == null || contact.OrganizationId != reservation.OrganizationId)
            {
                _logger.LogError("[Number CardNotSaved] ConsentID={ConsentId} ReservationId={ReservationId} Reason=NoContact", consentId, reservation.ReservationId);
                return;
            }

            var cardTypeId = MapNumberCardType(card.CardType);
            if (cardTypeId == null)
                _logger.LogWarning("[Number CardTypeUnknown] ConsentID={ConsentId} CardType={CardType}; saved as Visa", consentId, card.CardType);

            var name = string.Join(' ', new[] { card.FirstName, card.LastName }.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part!.Trim()));

            var saved = await _contactCardStore.SaveNumberCardAsync(contact, new ContactCard
            {
                CardTypeId = cardTypeId ?? (int)CardType.Visa,
                CardName = name,
                LastFour = ContactCardStore.ExtractLastFour(card.CardNumber),
                ExpirationDate = NormalizeExpiration(card.ExpireDate),
                NumberConsentId = (int)consentId
            }, SystemUserId);

            HttpContext.Items[NumberCardItemKey] = saved.ContactCardId;
            _logger.LogError("[Number CardSaved] ConsentID={ConsentId} ContactId={ContactId} ContactCardId={ContactCardId}",
                consentId, contact.ContactId, saved.ContactCardId);
        }
        catch (Exception ex)
        {
            // The token is still on the reservation; the card can be saved again later.
            _logger.LogError(ex, "[Number CardNotSaved] ConsentID={ConsentId} ReservationId={ReservationId}", consentId, reservation.ReservationId);
        }
    }

    // Number uses both names (Visa) and codes (VI, MC, DS, AX, DC) depending on the call.
    private static int? MapNumberCardType(string? cardType)
    {
        var value = new string((cardType ?? string.Empty).Where(char.IsLetter).ToArray()).ToUpperInvariant();
        return value switch
        {
            "VISA" or "VI" => (int)CardType.Visa,
            "MC" or "MASTERCARD" or "MASTER" => (int)CardType.MasterCard,
            "DS" or "DI" or "DISC" or "DISCOVER" => (int)CardType.Discover,
            "AMEX" or "AMERICANEXPRESS" or "AX" or "AE" => (int)CardType.AmericanExpress,
            "DC" or "DINERS" or "DINERSCLUB" => (int)CardType.Diners,
            _ => null
        };
    }

    // Number returns "12/28" or "1228". Store MM/YY.
    private static string? NormalizeExpiration(string? expireDate)
    {
        var digits = new string((expireDate ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digits.Length == 6)
            digits = digits[..2] + digits[4..];
        return digits.Length == 4 ? $"{digits[..2]}/{digits[2..]}" : null;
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

}
