using Microsoft.AspNetCore.Authorization;
using RentAll.Domain.Models.Accounting;
using RentAll.Infrastructure.Services;

namespace RentAll.Api.Controllers;

/// <summary>
/// Public endpoints behind the payment pages (payments/pay-request and payments/pay-response). The payer has no
/// RentAll login; the emailed link's token (Accounting.PaymentLink) is what identifies the reservation.
/// </summary>
public partial class ReservationController
{
    /// <summary>What the pay-request page shows: who is asking, and for which reservation.</summary>
    [AllowAnonymous]
    [HttpGet("external/pay-request/{token}")]
    public async Task<IActionResult> GetPayRequest(string token)
    {
        var request = new PayRequestRequestDto(token);
        var (isValid, errorMessage) = request.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        try
        {
            var (link, reservation, organization, error) = await LoadPaymentLinkAsync(request.Token);
            if (error != null)
                return error;

            var office = await _organizationRepository.GetOfficeByIdAsync(reservation!.OfficeId, reservation.OrganizationId);
            var logoUrl = StoragePathBuilder.PublicOfficeLogoUrl(_storageSettings.AzureBlobBaseUrl, reservation.OrganizationId, office?.Name);
            var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(reservation.OrganizationId, reservation.OfficeId);
            // The link's payer (the Tenant Incidentals tenant when the link was sent to them), not always the reservation's contact.
            var payerName = PayerName(await ResolvePayerContactAsync(reservation), reservation);
            var tenantName = string.Join(' ', new[] { payerName.First, payerName.Last }.Where(part => !string.IsNullOrWhiteSpace(part))).Trim();
            return Ok(new PayRequestResponseDto(link!, reservation, organization!, office, logoUrl, accountingOffice, tenantName, IsContactOnlyPayment));
        }
        catch (Exception ex)
        {
            LogApplicationError(ex, "GetPayRequest", null);
            return ServerError("The payment request could not be loaded.");
        }
    }

    /// <summary>Starts a fresh Number card form for the pay-request page to show in its iFrame.</summary>
    [AllowAnonymous]
    [HttpPost("external/pay-request/{token}/card-form")]
    public async Task<IActionResult> CreatePayRequestCardForm(string token)
    {
        var request = new PayRequestRequestDto(token);
        var (isValid, errorMessage) = request.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        int? officeId = null;
        try
        {
            var (link, reservation, organization, error) = await LoadPaymentLinkAsync(request.Token);
            if (error != null)
                return error;
            officeId = reservation!.OfficeId;

            // Number returns the payer to the organization's pay-response page (inside the iFrame) with ?TXID=..&CID=..
            var pages = await ResolvePaymentPagesAsync(reservation.OrganizationId, reservation.OfficeId);
            var redirectUrl = pages.ResponseUrl + "/" + Uri.EscapeDataString(link!.Token);
            var formUrl = await CreateNumberCardFormUrlAsync(organization!, reservation, redirectUrl, HttpContext.RequestAborted);
            return Ok(new PayRequestFormResponseDto(formUrl));
        }
        catch (InvalidOperationException ex)
        {
            LogApplicationError(ex, "CreatePayRequestCardForm", officeId);
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            LogApplicationError(ex, "CreatePayRequestCardForm", officeId);
            return ServerError("The card form could not be started.");
        }
    }

    /// <summary>
    /// The pay-response page sends what Number returned (?TXID=..&amp;CID=..). The consent is confirmed with Number,
    /// saved to the reservation and the contact's card, and its subscription put on hold; then the link is marked done.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("external/pay-response/{token}")]
    public async Task<IActionResult> ReceivePayResponse(string token, [FromQuery(Name = "TXID")] string? txId = null, [FromQuery(Name = "CID")] string? consentId = null)
    {
        // Read as text: the Save Card on File form returns a blank TXID (no transaction at $0), which a number parameter rejects.
        _logger.LogError("[Number CardFormReturned] Query={Query}", Request.QueryString.Value);
        var request = new PayResponseRequestDto(token, ParseNumberId(txId), ParseNumberId(consentId));
        var (isValid, errorMessage) = request.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        try
        {
            var (link, reservation, organization, error) = await LoadPaymentLinkAsync(request.Token);
            if (error != null)
                return error;

            var result = await ProcessNumberReturnAsync(reservation!, request.ConsentId);
            // When the payer isn't the reservation's own contact (a Tenant Incidentals tenant, or no reservation), the card
            // is saved to the contact only, so that is what counts.
            var saved = request.ConsentId > 0
                && (result.ReservationConsentId == request.ConsentId || (!PayerIsReservationContact(reservation!) && result.ContactCardId.HasValue));
            if (saved)
            {
                await _accountingRepository.CompletePaymentLinkByTokenAsync(link!.Token);
                // Only the first completion sends it, so reopening the pay-response page doesn't email the tenant again.
                if (link.CompletedOn == null)
                    await TrySendPaymentReceivedEmailAsync(link, reservation!, organization!);
            }

            return Ok(new PayResponseResponseDto(saved, request.ConsentId, result.ReservationCode, result.Consent, result.Website));
        }
        catch (Exception ex)
        {
            LogApplicationError(ex, "ReceivePayResponse", null);
            return ServerError("The payment response could not be processed.");
        }
    }

    // Number's TXID/CID as a number; blank or unreadable is 0 (not sent).
    private static long ParseNumberId(string? value) =>
        long.TryParse(value?.Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var id) ? id : 0;

    /// <summary>
    /// ACH Debit: saves the tenant's bank account with Number (ACH/Combo at $0, so nothing is debited) and keeps the
    /// returned ConsentID on the tenant contact's bank account (ContactBank), with the account number encrypted.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("external/pay-request/{token}/ach")]
    public async Task<IActionResult> SavePayRequestAch(string token, [FromBody] PayRequestAchRequestDto dto)
    {
        if (dto == null)
            return BadRequest("Bank account details are required.");
        dto.Token = (token ?? string.Empty).Trim();
        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        int? officeId = null;
        try
        {
            var (link, reservation, organization, error) = await LoadPaymentLinkAsync(dto.Token);
            if (error != null)
                return error;
            officeId = reservation!.OfficeId;

            var office = await _organizationRepository.GetOfficeByIdAsync(reservation.OfficeId, reservation.OrganizationId);
            var referenceNo = (office?.UseExternalRefNo == true ? reservation.ExternalRefNo : reservation.ReservationCode)?.Trim();
            var contact = await ResolvePayerContactAsync(reservation);

            var ach = dto.ToModel();
            ach.Email = contact?.Email?.Trim();
            ach.Phone = contact?.Phone?.Trim();
            ach.Address1 = contact?.Address1?.Trim();
            ach.City = contact?.City?.Trim();
            ach.State = contact?.State?.Trim();
            ach.Zip = contact?.Zip?.Trim();
            ach.ServiceDescription = IsContactOnlyPayment ? "Payment method on file" : $"Reservation {referenceNo ?? reservation.ReservationCode}";
            ach.ClientRefId = referenceNo ?? reservation.ReservationCode;
            ach.RpGuid = reservation.ReservationId.ToString();

            var result = await WithNumberSessionAsync(organization!, reservation.OfficeId,
                session => _numberService.CreateAchConsentAsync(session, ach, HttpContext.RequestAborted), HttpContext.RequestAborted);
            if (!result.Saved || result.ConsentId > int.MaxValue)
            {
                _logger.LogError("[Number BankAccountNotSaved] ReservationId={ReservationId} ErrCode={ErrCode} ErrMsg={ErrMsg} RespMsg={RespMsg}",
                    reservation.ReservationId, result.ErrCode, result.ErrMsg, result.RespMsg);
                return Ok(new PayRequestAchResponseDto(result));
            }

            var bank = new ContactBank
            {
                OrganizationId = reservation.OrganizationId,
                OfficeId = reservation.OfficeId,
                BankAccountTypeId = dto.AccountType,
                NameOnAccount = dto.NameOnAccount.Trim(),
                BankName = dto.BankName.Trim(),
                RoutingNumber = dto.RoutingDigits,
                LastFour = dto.AccountLast4,
                NumberConsentId = (int)result.ConsentId,
                ReservationId = IsContactOnlyPayment ? null : reservation.ReservationId,
                AuthorizedOn = DateTimeOffset.UtcNow
            };
            // The tenant contact's bank account (ContactBank) is created or replaced and linked. Without a contact, the
            // account is kept on its own row for the reservation.
            var saved = contact != null
                ? await _contactBankStore.SaveAsync(contact, bank, dto.AccountDigits, link!.CreatedBy)
                : await _contactBankStore.UpsertAsync(reservation.OrganizationId, reservation.OfficeId, null, bank, dto.AccountDigits);
            await _accountingRepository.CompletePaymentLinkByTokenAsync(link!.Token);
            _logger.LogError("[Number BankAccountSaved] ReservationId={ReservationId} ConsentID={ConsentId} AccountLast4={AccountLast4}",
                reservation.ReservationId, saved.NumberConsentId, saved.LastFour);
            return Ok(new PayRequestAchResponseDto(saved));
        }
        catch (InvalidOperationException ex)
        {
            LogApplicationError(ex, "SavePayRequestAch", officeId);
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            LogApplicationError(ex, "SavePayRequestAch", officeId);
            return ServerError("The bank account could not be saved.");
        }
    }

    /// <summary>Finds the link (token already checked by the request DTO), its reservation and organization; returns an error result when it can't be used.</summary>
    private async Task<(PaymentLink? Link, Reservation? Reservation, Organization? Organization, IActionResult? Error)> LoadPaymentLinkAsync(string token)
    {
        var link = await _accountingRepository.GetPaymentLinkByTokenAsync(token);
        if (link == null)
            return (null, null, null, NotFound("This payment link is not valid."));
        // The payer isn't signed in: tag this request's log rows (including the Number request and response rows) with the link's organization so they show in its Application Log.
        SetApplicationLogContext(link.OrganizationId, link.OfficeId);
        if (link.ExpiresOn < DateTimeOffset.UtcNow)
            return (link, null, null, StatusCode(StatusCodes.Status410Gone, "This payment link has expired. Please ask for a new one."));

        Reservation? reservation;
        if (link.ReservationId is { } linkReservationId && linkReservationId != Guid.Empty)
        {
            reservation = await _reservationRepository.GetReservationByIdAsync(linkReservationId);
            if (reservation == null || reservation.OrganizationId != link.OrganizationId)
                return (link, null, null, NotFound("This payment link is not valid."));
        }
        else
        {
            // No reservation (card on file for the contact only): the contact stands in for the reservation.
            var payer = link.ContactId is { } payerContactId && payerContactId != Guid.Empty
                ? await _contactRepository.GetContactByIdAsync(payerContactId)
                : null;
            if (payer == null || payer.OrganizationId != link.OrganizationId)
                return (link, null, null, NotFound("This payment link is not valid."));
            reservation = BuildContactOnlyPaymentReservation(payer, link.OfficeId);
        }

        var organization = await _organizationRepository.GetOrganizationByIdAsync(link.OrganizationId);
        if (organization == null)
            return (link, reservation, null, NotFound("This payment link is not valid."));

        // A link for the Tenant Incidentals tenant: every step of this request pays as that contact.
        if (link.ContactId is { } payerId && payerId != Guid.Empty)
            HttpContext.Items[PayerContactItemKey] = payerId;

        return (link, reservation, organization, null);
    }

}
