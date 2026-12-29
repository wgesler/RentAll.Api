using Microsoft.AspNetCore.Authorization;
using RentAll.Domain.Models.PaymentGateways;

namespace RentAll.Api.Controllers;

/// <summary>
/// Number (EasyPay) only: the endpoints Number calls or redirects to, in Number's own format (CID, TXID). Another
/// provider gets its own file like this one.
/// </summary>
public partial class PaymentGatewayController
{
    /// <summary>
    /// Number's Silent Post (the form's PostURL): called in the background when the payer saves a card, even if they
    /// close the page before Number sends them back. Carries only the consent ID (?CID=..); the reservation is in the
    /// path. Nothing is taken on trust: the consent is confirmed with Number and must belong to this reservation.
    /// Saving twice (this and the pay-response page) is safe.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("~/api/reservation/external/number-payment/{reservationId:guid}")]
    [HttpPost("~/api/reservation/external/number-payment/{reservationId:guid}")]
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

            await _paymentGatewayManager.SaveCardAsync(organization, reservation, consentId, PayerContactId, HttpContext.RequestAborted);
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
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var (link, reservation, organization, error) = await LoadPaymentLinkAsync(request.Token);
            if (error != null)
                return error;

            var result = await ProcessNumberReturnAsync(reservation!, request.ConsentId);
            // The card is kept on the payer's contact (the reservation's contact, a Tenant Incidentals tenant, or a contact
            // with no reservation), so that is what counts.
            var saved = request.ConsentId > 0 && result.ContactCardId.HasValue;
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
            return ServerError("Your card could not be confirmed. Please contact us.");
        }
    }

    // Number's TXID/CID as a number; blank or unreadable is 0 (not sent).
    private static long ParseNumberId(string? value) =>
        long.TryParse(value?.Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var id) ? id : 0;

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

            if (consentId > 0)
            {
                var saveOutcome = await _paymentGatewayManager.SaveCardAsync(organization, reservation, consentId, PayerContactId, HttpContext.RequestAborted);
                result.Outcome = saveOutcome.Message != null ? $"{saveOutcome.StatusCode}: {saveOutcome.Message}" : saveOutcome.StatusCode.ToString();
                result.Consent = saveOutcome.Card;
                result.ContactCardId = saveOutcome.ContactCardId;
            }
            else
                result.Outcome = "Number sent no CID";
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

    private sealed class NumberReturnResult
    {
        public Guid ReservationId { get; set; }
        public string? ReservationCode { get; set; }
        /// <summary>Every query value Number put on the redirect.</summary>
        public Dictionary<string, string> Query { get; set; } = new();
        public long ConsentId { get; set; }
        public string? Outcome { get; set; }
        public PaymentGatewayCard? Consent { get; set; }
        public int? ContactCardId { get; set; }
        public string? Website { get; set; }
    }
}
