using Microsoft.AspNetCore.Authorization;
using RentAll.Api.Dtos.PaymentGateways;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Models.Accounting;

namespace RentAll.Api.Controllers;

/// <summary>
/// Card and ACH payments through the office's payment gateway (Number today): payment links and emails, the public
/// pay pages, charging a card or bank account on file, and the gateway reports. The thinking is in
/// PaymentGatewayManager; anything specific to one provider is in its own file (PaymentGatewayController.Number.cs).
/// </summary>
[ApiController]
[Route("api/payment-gateway")]
[Authorize]
public partial class PaymentGatewayController : BaseController
{
    private readonly IPaymentGatewayManager _paymentGatewayManager;
    private readonly IAccountingManager _accountingManager;
    private readonly IAccountingRepository _accountingRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IReservationRepository _reservationRepository;
    private readonly IContactRepository _contactRepository;
    private readonly IFileService _fileService;
    private readonly ILogger<PaymentGatewayController> _logger;

    public PaymentGatewayController(IPaymentGatewayManager paymentGatewayManager, IAccountingManager accountingManager, IAccountingRepository accountingRepository, IOrganizationRepository organizationRepository, IReservationRepository reservationRepository, IContactRepository contactRepository, IFileService fileService, ILogger<PaymentGatewayController> logger)
    {
        _paymentGatewayManager = paymentGatewayManager;
        _accountingManager = accountingManager;
        _accountingRepository = accountingRepository;
        _organizationRepository = organizationRepository;
        _reservationRepository = reservationRepository;
        _contactRepository = contactRepository;
        _fileService = fileService;
        _logger = logger;
    }

    #region Payment Links
    /// <summary>
    /// Emails the payment request. contactId (optional): the reservation's Tenant Incidentals tenant, who then gets the
    /// email and whose card or bank account is saved; without it, the reservation's first contact, as before.
    /// </summary>
    [HttpPost("reservation/{reservationId:guid}/payment-request-email")]
    public async Task<IActionResult> SendReservationPaymentRequestEmail(Guid reservationId, [FromQuery] Guid? contactId = null)
    {
        var request = new PaymentLinkRequestDto(reservationId);
        var (isValid, errorMessage) = request.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        Reservation? reservation = null;
        try
        {
            reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
            if (reservation == null)
                return NotFound("The reservation could not be found. Please refresh the page and try again.");

            // Tenant Incidentals: the tenant pays their own charges, so the link is for them (only that tenant is accepted).
            var payerError = await UseTenantIncidentalsPayerAsync(reservation, contactId);
            if (payerError != null)
                return BadRequest(payerError);

            return await SendPaymentRequestEmailCoreAsync(reservation);
        }
        catch (InvalidOperationException ex)
        {
            LogApplicationError(ex, "SendPaymentRequestEmail", reservation?.OfficeId);
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            LogApplicationError(ex, "SendPaymentRequestEmail", reservation?.OfficeId);
            return ServerError("The payment request email could not be sent.");
        }
    }

    /// <summary>
    /// Emails a payment request to any contact (tenant, company, owner, vendor). The link is the contact's; their current
    /// reservation (or next one) is included when they have one, as a reservation contact or its Tenant Incidentals
    /// tenant. Without one, the card or bank account is kept on file for the contact only.
    /// </summary>
    [HttpPost("contact/{contactId:guid}/payment-request-email")]
    public async Task<IActionResult> SendContactPaymentRequestEmail(Guid contactId)
    {
        if (contactId == Guid.Empty)
            return BadRequest("Contact is required.");

        int? officeId = null;
        try
        {
            var contact = await _contactRepository.GetContactByIdsAsync(contactId, CurrentOrganizationId);
            if (contact == null)
                return NotFound("The contact could not be found. Please refresh the page and try again.");
            officeId = contact.OfficeId;

            HttpContext.Items[PayerContactItemKey] = contactId;
            var current = await _reservationRepository.GetCurrentReservationForContactAsync(contactId, CurrentOrganizationId);
            var reservation = current is { } found
                ? await _reservationRepository.GetReservationByIdAsync(found.ReservationId, CurrentOrganizationId)
                : null;
            reservation ??= BuildContactOnlyPaymentReservation(contact, contact.OfficeId);
            officeId = reservation.OfficeId;

            return await SendPaymentRequestEmailCoreAsync(reservation);
        }
        catch (InvalidOperationException ex)
        {
            LogApplicationError(ex, "SendContactPaymentRequestEmail", officeId);
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            LogApplicationError(ex, "SendContactPaymentRequestEmail", officeId);
            return ServerError("The payment request email could not be sent.");
        }
    }

    /// <summary>Creates the payment link and emails the Payment Request template to the payer (see ResolvePayerContactAsync).</summary>
    private async Task<IActionResult> SendPaymentRequestEmailCoreAsync(Reservation reservation)
    {
        var outcome = await _paymentGatewayManager.SendPaymentRequestEmailAsync(reservation, PayerContactId, IsContactOnlyPayment, CurrentUser);
        if (outcome.NotFoundMessage != null)
            return NotFound(outcome.NotFoundMessage);
        if (outcome.ErrorMessage != null)
            return BadRequest(outcome.ErrorMessage);
        if (outcome.EmailStatus == EmailStatus.Succeeded)
            return Ok(new PaymentLinkResponseDto(outcome.PaymentUrl));
        if (outcome.EmailStatus == EmailStatus.Failed)
        {
            // The mail service's own text is for the log, not the user.
            _logger.LogError("Payment request email failed. ReservationId={ReservationId} LastError={LastError}", reservation.ReservationId, outcome.LastError);
            return BadRequest("The payment request email could not be sent. Please try again later, or contact your administrator.");
        }
        return Accepted(new PaymentLinkResponseDto(outcome.PaymentUrl));
    }

    /// <summary>
    /// Emails the tenant the Payment Received template once their card is saved through a payment link. A missing template
    /// or a failed send goes to the Application Log and never fails the card save.
    /// </summary>
    private async Task TrySendPaymentReceivedEmailAsync(PaymentLink link, Reservation reservation, Organization organization)
    {
        try
        {
            await _paymentGatewayManager.SendPaymentReceivedEmailAsync(link, reservation, organization, PayerContactId, IsContactOnlyPayment);
        }
        catch (Exception ex)
        {
            LogApplicationError(ex, "SendPaymentReceivedEmail", reservation.OfficeId);
        }
    }
    #endregion

    #region Pay Page
    // Public endpoints behind the payment pages (payments/pay-request and payments/pay-response). The payer has no
    // RentAll login; the emailed link's token (Accounting.PaymentLink) is what identifies the reservation.
    /// <summary>What the pay-request page shows: who is asking, and for which reservation.</summary>
    [AllowAnonymous]
    [HttpGet("external/pay-request/{token}")]
    public async Task<IActionResult> GetPayRequest(string token)
    {
        var request = new PayRequestRequestDto(token);
        var (isValid, errorMessage) = request.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var (link, reservation, organization, error) = await LoadPaymentLinkAsync(request.Token);
            if (error != null)
                return error;

            var office = await _organizationRepository.GetOfficeByIdAsync(reservation!.OfficeId, reservation.OrganizationId);
            var logoUrl = _fileService.GetPublicOfficeLogoUrl(reservation.OrganizationId, office?.Name, office?.LogoPath);
            var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(reservation.OrganizationId, reservation.OfficeId);
            // The link's payer (the Tenant Incidentals tenant when the link was sent to them), not always the reservation's contact.
            var payerName = RentAll.Domain.Managers.PaymentGatewayManager.PayerName(await ResolvePayerContactAsync(reservation), reservation);
            var tenantName = string.Join(' ', new[] { payerName.First, payerName.Last }.Where(part => !string.IsNullOrWhiteSpace(part))).Trim();
            // The payer's own cards on file (the Tenant Incidentals tenant's when the link was sent to them).
            var hasCardOnFile = (await _paymentGatewayManager.GetChargeableCardsAsync(reservation, PayerContactId)).Count > 0;
            return Ok(new PayRequestResponseDto(link!, reservation, organization!, office, logoUrl, accountingOffice, tenantName, hasCardOnFile, IsContactOnlyPayment));
        }
        catch (Exception ex)
        {
            LogApplicationError(ex, "GetPayRequest", null);
            return ServerError("This payment request could not be loaded. Please try again later, or contact us.");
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
            return BadRequest(errorMessage ?? "Invalid request data.");

        int? officeId = null;
        try
        {
            var (link, reservation, organization, error) = await LoadPaymentLinkAsync(request.Token);
            if (error != null)
                return error;
            officeId = reservation!.OfficeId;

            // Number returns the payer to the organization's pay-response page (inside the iFrame) with ?TXID=..&CID=..
            var pages = await _paymentGatewayManager.GetPaymentPagesAsync(reservation.OrganizationId, reservation.OfficeId);
            var redirectUrl = pages.ResponseUrl + "/" + Uri.EscapeDataString(link!.Token);
            var formUrl = await _paymentGatewayManager.CreateCardFormUrlAsync(organization!, reservation, PayerContactId, redirectUrl, HttpContext.RequestAborted);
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
            return BadRequest(errorMessage ?? "Invalid request data.");

        int? officeId = null;
        try
        {
            var (link, reservation, organization, error) = await LoadPaymentLinkAsync(dto.Token);
            if (error != null)
                return error;
            officeId = reservation!.OfficeId;

            var bank = new ContactBank
            {
                BankAccountTypeId = dto.AccountType,
                NameOnAccount = dto.NameOnAccount.Trim(),
                BankName = dto.BankName.Trim(),
                RoutingNumber = dto.RoutingDigits,
                LastFour = dto.AccountLast4
            };
            var outcome = await _paymentGatewayManager.SavePayRequestBankAsync(link!, organization!, reservation, PayerContactId, IsContactOnlyPayment, dto.ToModel(), bank, dto.AccountDigits, HttpContext.RequestAborted);
            if (outcome.SavedBank == null)
                return Ok(new PayRequestAchResponseDto(outcome.Result!));
            return Ok(new PayRequestAchResponseDto(outcome.SavedBank));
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
            return (null, null, null, NotFound("This payment link is not valid. Please ask for a new one."));
        // The payer isn't signed in: tag this request's log rows (including the Number request and response rows) with the link's organization so they show in its Application Log.
        SetApplicationLogContext(link.OrganizationId, link.OfficeId);
        if (link.ExpiresOn < DateTimeOffset.UtcNow)
            return (link, null, null, StatusCode(StatusCodes.Status410Gone, "This payment link has expired. Please ask for a new one."));

        Reservation? reservation;
        if (link.ReservationId is { } linkReservationId && linkReservationId != Guid.Empty)
        {
            reservation = await _reservationRepository.GetReservationByIdAsync(linkReservationId);
            if (reservation == null || reservation.OrganizationId != link.OrganizationId)
                return (link, null, null, NotFound("This payment link is not valid. Please ask for a new one."));
        }
        else
        {
            // No reservation (card on file for the contact only): the contact stands in for the reservation.
            var payer = link.ContactId is { } payerContactId && payerContactId != Guid.Empty
                ? await _contactRepository.GetContactByIdAsync(payerContactId)
                : null;
            if (payer == null || payer.OrganizationId != link.OrganizationId)
                return (link, null, null, NotFound("This payment link is not valid. Please ask for a new one."));
            reservation = BuildContactOnlyPaymentReservation(payer, link.OfficeId);
        }

        var organization = await _organizationRepository.GetOrganizationByIdAsync(link.OrganizationId);
        if (organization == null)
            return (link, reservation, null, NotFound("This payment link is not valid. Please ask for a new one."));

        // A link for the Tenant Incidentals tenant: every step of this request pays as that contact.
        if (link.ContactId is { } payerId && payerId != Guid.Empty)
            HttpContext.Items[PayerContactItemKey] = payerId;

        return (link, reservation, organization, null);
    }
    #endregion

    #region Charge On File
    /// <summary>
    /// Whether the payer has a card and a bank account saved with the gateway: the reservation's contact, or its Tenant
    /// Incidentals tenant when contactId is given. The reservation screen uses it to show Charge Card / Charge Bank.
    /// </summary>
    [HttpGet("reservation/{reservationId:guid}/on-file")]
    public async Task<IActionResult> GetPaymentMethodsOnFile(Guid reservationId, [FromQuery] Guid? contactId = null)
    {
        int? officeId = null;
        try
        {
            var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
            if (reservation == null)
                return NotFound("The reservation could not be found. Please refresh the page and try again.");
            officeId = reservation.OfficeId;
            var payerError = await UseTenantIncidentalsPayerAsync(reservation, contactId);
            if (payerError != null)
                return BadRequest(payerError);

            var hasCardOnFile = (await _paymentGatewayManager.GetChargeableCardsAsync(reservation, PayerContactId)).Count > 0;
            var hasBankOnFile = (await _paymentGatewayManager.GetBankOnFileAsync(reservation, PayerContactId)).BankId is > 0;
            return Ok(new PaymentMethodsOnFileResponseDto(hasCardOnFile, hasBankOnFile));
        }
        catch (Exception ex)
        {
            LogApplicationError(ex, "GetPaymentMethodsOnFile", officeId);
            return ServerError("The payment methods on file could not be loaded.");
        }
    }

    /// <summary>
    /// What the Charge Card on File dialog offers: the tenant's cards saved with Number (default first), each with its
    /// card type's surcharge percentage, and the balance due before surcharge.
    /// </summary>
    [HttpGet("reservation/{reservationId:guid}/charge-card-on-file/options")]
    public async Task<IActionResult> GetChargeCardOnFileOptions(Guid reservationId, [FromQuery] Guid? contactId = null)
    {
        int? officeId = null;
        try
        {
            var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
            if (reservation == null)
                return NotFound("The reservation could not be found. Please refresh the page and try again.");
            officeId = reservation.OfficeId;
            var payerError = await UseTenantIncidentalsPayerAsync(reservation, contactId);
            if (payerError != null)
                return BadRequest(payerError);

            var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(reservation.OrganizationId, reservation.OfficeId);
            var response = new ChargeCardOnFileOptionsResponseDto();
            foreach (var card in await _paymentGatewayManager.GetChargeableCardsAsync(reservation, PayerContactId))
            {
                response.Cards.Add(new ChargeCardOptionDto
                {
                    ContactCardId = card.ContactCardId,
                    Label = RentAll.Domain.Managers.PaymentGatewayManager.CardLabel(card),
                    CardTypeId = card.CardTypeId,
                    ExpirationDate = card.ExpirationDate,
                    SurchargePercent = card.DisableSurcharge ? 0 : accountingOffice?.GetCreditCardFeePercentage((CardType)card.CardTypeId) ?? 0,
                    IsDefault = card.IsDefault
                });
            }

            // Everything owed, before surcharge: a plan for more than any balance covers every unpaid invoice.
            var everything = await _accountingManager.PlanCardSurchargeAsync(reservation, decimal.MaxValue / 2, CardType.Visa, disableSurcharge: true, TenantPayerContactId(reservation));
            response.BalanceDue = everything.ChargeAmount;
            response.Invoices = everything.Items
                .Select(item => new ChargeCardInvoiceDueDto { InvoiceId = item.InvoiceId, InvoiceCode = item.InvoiceCode, BalanceDue = item.ChargeAmount })
                .ToList();
            return Ok(response);
        }
        catch (Exception ex)
        {
            LogApplicationError(ex, "GetChargeCardOnFileOptions", officeId);
            return ServerError("The cards on file could not be loaded.");
        }
    }

    /// <summary>
    /// Charges the card staff picked (the tenant's default when none is given) for the amount entered plus that card
    /// type's surcharge. The charge is split across the reservation's unpaid invoices oldest first; once approved, each
    /// invoice's creation-time surcharge is replaced with this card's surcharge on its share, and the payment is applied.
    /// </summary>
    [HttpPost("reservation/{reservationId:guid}/charge-card-on-file")]
    public async Task<IActionResult> ChargeCardOnFile(Guid reservationId, [FromBody] ChargeCardOnFileRequestDto dto, [FromQuery] Guid? contactId = null)
    {
        if (dto == null)
            return BadRequest("Charge information is required.");
        dto.ReservationId = reservationId;
        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        var amount = dto.Amount;
        int? officeId = null;
        try
        {
            var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
            if (reservation == null)
                return NotFound("The reservation could not be found. Please refresh the page and try again.");
            officeId = reservation.OfficeId;
            var payerError = await UseTenantIncidentalsPayerAsync(reservation, contactId);
            if (payerError != null)
                return BadRequest(payerError);

            var organization = await _organizationRepository.GetOrganizationByIdAsync(CurrentOrganizationId);
            if (organization == null)
                return NotFound("The organization could not be found. Please refresh the page and try again.");

            var cards = await _paymentGatewayManager.GetChargeableCardsAsync(reservation, PayerContactId);
            var card = dto.ContactCardId is > 0
                ? cards.FirstOrDefault(item => item.ContactCardId == dto.ContactCardId)
                : cards.FirstOrDefault(item => item.IsDefault) ?? cards.FirstOrDefault();
            if (card == null)
                return BadRequest(dto.ContactCardId is > 0
                    ? "That card is not on file for this reservation's tenant."
                    : "This tenant does not have a card on file.");

            var outcome = await _paymentGatewayManager.ChargeCardOnFileAsync(organization, reservation, card, amount, dto.InvoiceIds, TenantPayerContactId(reservation), CurrentUser, HttpContext.RequestAborted);
            if (outcome.ErrorMessage != null)
                return BadRequest(outcome.ErrorMessage);

            var response = new ChargeCardOnFileResponseDto(outcome.Result!, outcome.RequestedAmount, outcome.ApprovedAmount, outcome.Label, outcome.Payment, outcome.Message);
            response.ChargeAmount = outcome.Plan!.ChargeAmount;
            response.SurchargePercent = outcome.Plan.SurchargePercent;
            response.SurchargeAmount = outcome.Plan.SurchargeAmount;
            return Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            LogApplicationError(ex, "ChargeCardOnFile", officeId);
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            LogApplicationError(ex, "ChargeCardOnFile", officeId);
            return ServerError("An error occurred while charging the card on file");
        }
    }

    /// <summary>
    /// ACH Debit: debits the bank account Number saved for the reservation's tenant (ACH/ProcPayment), for an amount
    /// staff enter, and applies it to the reservation's unpaid invoices oldest first as an ACH payment.
    /// </summary>
    [HttpPost("reservation/{reservationId:guid}/charge-bank-on-file")]
    public async Task<IActionResult> ChargeBankOnFile(Guid reservationId, [FromBody] ChargeCardOnFileRequestDto dto, [FromQuery] Guid? contactId = null)
    {
        if (dto == null)
            return BadRequest("Debit information is required.");
        dto.ReservationId = reservationId;
        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        var amount = dto.Amount;
        int? officeId = null;
        try
        {
            var reservation = await _reservationRepository.GetReservationByIdAsync(reservationId, CurrentOrganizationId);
            if (reservation == null)
                return NotFound("The reservation could not be found. Please refresh the page and try again.");
            officeId = reservation.OfficeId;
            var payerError = await UseTenantIncidentalsPayerAsync(reservation, contactId);
            if (payerError != null)
                return BadRequest(payerError);

            var organization = await _organizationRepository.GetOrganizationByIdAsync(CurrentOrganizationId);
            if (organization == null)
                return NotFound("The organization could not be found. Please refresh the page and try again.");

            var (consentId, bankLabel) = await _paymentGatewayManager.GetBankOnFileAsync(reservation, PayerContactId);
            if (consentId is not > 0)
                return BadRequest("This tenant does not have a bank account on file.");

            var outcome = await _paymentGatewayManager.ChargeBankOnFileAsync(organization, reservation, consentId.Value, bankLabel, amount, dto.InvoiceIds, TenantPayerContactId(reservation), CurrentUser, HttpContext.RequestAborted);
            if (outcome.ErrorMessage != null)
                return BadRequest(outcome.ErrorMessage);

            return Ok(new ChargeCardOnFileResponseDto(outcome.Result!, outcome.RequestedAmount, outcome.ApprovedAmount, outcome.Label, outcome.Payment, outcome.Message));
        }
        catch (InvalidOperationException ex)
        {
            LogApplicationError(ex, "ChargeBankOnFile", officeId);
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            LogApplicationError(ex, "ChargeBankOnFile", officeId);
            return ServerError("An error occurred while debiting the bank account on file");
        }
    }
    #endregion

    #region Reports
    // Accounting > Reports > Payment Transactions, ACH Returns and Settlements: what the gateway processed for an office,
    // read live from the gateway.
    /// <summary>Every card and ACH transaction in the range, matched to the RentAll payment recorded for it.</summary>
    [HttpPost("report/transactions")]
    public async Task<IActionResult> GetTransactions([FromBody] GetPaymentGatewayReportDto dto, CancellationToken cancellationToken)
    {
        return await RunReportAsync(dto, "Number transactions", async organization =>
        {
            var status = dto.Status == -1 ? (int?)null : dto.Status;
            var matches = await _paymentGatewayManager.GetTransactionsAsync(organization, dto.OfficeId, dto.StartDate, dto.EndDate, status, dto.IncludesCard, dto.IncludesAch, cancellationToken);
            return matches.Select(match => new PaymentGatewayTransactionReportRowDto(match.Transaction, match.Payment)).ToList();
        });
    }

    /// <summary>ACH debits the bank returned (Number status Returned), created in the range, with the RentAll payment to reverse.</summary>
    [HttpPost("report/ach-returns")]
    public async Task<IActionResult> GetAchReturns([FromBody] GetPaymentGatewayReportDto dto, CancellationToken cancellationToken)
    {
        return await RunReportAsync(dto, "Number ACH returns", async organization =>
        {
            var matches = await _paymentGatewayManager.GetAchReturnsAsync(organization, dto.OfficeId, dto.StartDate, dto.EndDate, cancellationToken);
            return matches.Select(match => new PaymentGatewayTransactionReportRowDto(match.Transaction, match.Payment)).ToList();
        });
    }

    /// <summary>Number's settlement batches created in the range; Status: -1 all, 1 failed, 2 approved (Number's batch status codes).</summary>
    [HttpPost("report/settlements")]
    public async Task<IActionResult> GetSettlements([FromBody] GetPaymentGatewayReportDto dto, CancellationToken cancellationToken)
    {
        return await RunReportAsync(dto, "Number settlements", async organization =>
        {
            if (dto.Status is not (-1 or 1 or 2))
                throw new InvalidOperationException("Settlement status must be All, Approved or Failed");
            var status = dto.Status == -1 ? (int?)null : dto.Status;
            var batches = await _paymentGatewayManager.GetSettlementsAsync(organization, dto.OfficeId, dto.StartDate, dto.EndDate, status, cancellationToken);
            return batches.Select(batch => new PaymentGatewaySettlementReportRowDto(batch)).ToList();
        });
    }

    /// <summary>Checks the request, the office access and that the office uses Number, then runs the report.</summary>
    private async Task<IActionResult> RunReportAsync<T>(GetPaymentGatewayReportDto? dto, string reportName, Func<Organization, Task<T>> run)
    {
        if (dto == null)
            return BadRequest($"{reportName} search criteria is required.");
        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");
        if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.TryParse(id, out var officeId) && officeId == dto.OfficeId))
            return Unauthorized("You do not have access to this office. Please contact your administrator.");

        try
        {
            var organization = await _organizationRepository.GetOrganizationByIdAsync(CurrentOrganizationId);
            if (organization == null)
                return NotFound("The organization could not be found. Please refresh the page and try again.");
            var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(CurrentOrganizationId, dto.OfficeId);
            if (accountingOffice?.PaymentIntegrationTypeId != (int)PaymentIntegrationType.Number)
                return BadRequest("This office does not use Number. Please contact your administrator.");

            var report = await run(organization);
            return Ok(report);
        }
        catch (InvalidOperationException ex)
        {
            // Number's own answer (not set up, not reachable, query rejected): show it as is.
            _logger.LogWarning(ex, "{Report} failed for office {OfficeId}", reportName, dto.OfficeId);
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            return ServerErrorFromException(ex, reportName, $"The {reportName.ToLowerInvariant()} report could not be loaded.", dto.OfficeId);
        }
    }
    #endregion

    #region Payer
    /// <summary>The payer for this request (the payment link's contact), when it is not the reservation's first contact.</summary>
    private const string PayerContactItemKey = "PaymentLink.PayerContactId";

    /// <summary>Set when the payer has no reservation: the reservation passed around stands in for the contact.</summary>
    private const string NoReservationItemKey = "PaymentLink.NoReservation";
    /// <summary>The payer has no current or future reservation: card / bank on file for the contact only.</summary>
    private bool IsContactOnlyPayment => HttpContext.Items.ContainsKey(NoReservationItemKey);
    /// <summary>The payment link's contact for this request, when it is not the reservation's first contact.</summary>
    private Guid? PayerContactId => HttpContext.Items[PayerContactItemKey] as Guid?;

    /// <summary>The card is also the reservation's card on file only when the payer is the reservation's own contact.</summary>
    private bool PayerIsReservationContact(Reservation reservation)
        => RentAll.Domain.Managers.PaymentGatewayManager.PayerIsReservationContact(reservation, PayerContactId, IsContactOnlyPayment);

    /// <summary>The Tenant Incidentals tenant as payer for this request (validated); null when it's the reservation's contact.</summary>
    private Guid? TenantPayerContactId(Reservation reservation)
        => PayerIsReservationContact(reservation) ? null : PayerContactId;

    /// <summary>
    /// contactId other than the reservation's contact must be its Tenant Incidentals tenant; it then pays for this request
    /// (payment email, card / bank on file, charges). Returns an error message when it isn't.
    /// </summary>
    private async Task<string?> UseTenantIncidentalsPayerAsync(Reservation reservation, Guid? contactId)
    {
        var (payerContactId, errorMessage) = await _paymentGatewayManager.ResolveTenantIncidentalsPayerAsync(reservation, contactId);
        if (errorMessage != null)
            return errorMessage;
        if (payerContactId is { } payerId)
            HttpContext.Items[PayerContactItemKey] = payerId;
        return null;
    }

    /// <summary>A contact-only payment: marks this request as having no reservation and its payer as the contact; the manager builds the stand-in.</summary>
    private Reservation BuildContactOnlyPaymentReservation(Contact contact, int officeId)
    {
        HttpContext.Items[NoReservationItemKey] = true;
        HttpContext.Items[PayerContactItemKey] = contact.ContactId;
        return _paymentGatewayManager.BuildContactOnlyPaymentReservation(contact, officeId);
    }

    /// <summary>
    /// Who is paying: the payment link's contact when it has one (Tenant Incidentals tenant), otherwise the reservation's
    /// first contact. Used for the email, the card / bank form, and where the card or bank account is saved.
    /// </summary>
    private Task<Contact?> ResolvePayerContactAsync(Reservation reservation)
        => _paymentGatewayManager.GetPayerContactAsync(reservation, PayerContactId);
    #endregion
}
