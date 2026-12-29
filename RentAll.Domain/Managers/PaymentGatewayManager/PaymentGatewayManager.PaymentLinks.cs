using RentAll.Domain.Constants;
using RentAll.Domain.Enums;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Accounting;
using RentAll.Domain.Models.Common;
using RentAll.Domain.Models.PaymentGateways;

namespace RentAll.Domain.Managers;

public partial class PaymentGatewayManager
{
    /// <summary>How long an emailed payment link stays usable.</summary>
    private static readonly TimeSpan PaymentLinkLifetime = TimeSpan.FromDays(3);

    #region Payment Links
    /// <summary>
    /// Creates a payment link (Accounting.PaymentLink) for the reservation and returns the address of the organization's
    /// pay-request page with its token, plus the token itself. Nothing is sent to Number yet: the page asks for a fresh form each time it opens.
    /// payerContactId: the payment link's contact when it is not the reservation's first contact. isContactOnly: the payer
    /// has no reservation and the reservation passed in stands in for the contact.
    /// </summary>
    public async Task<(string Url, string Token)> CreatePaymentLinkAsync(Reservation reservation, Guid? payerContactId, bool isContactOnly, Guid createdBy)
    {
        var pages = await GetPaymentPagesAsync(reservation.OrganizationId, reservation.OfficeId);
        var link = await _accountingRepository.AddPaymentLinkAsync(new PaymentLink
        {
            Token = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24)).TrimEnd('=').Replace('+', '-').Replace('/', '_'),
            OrganizationId = reservation.OrganizationId,
            OfficeId = reservation.OfficeId,
            // Contact based: always the payer; the reservation only when they have one.
            ReservationId = isContactOnly ? null : reservation.ReservationId,
            ContactId = payerContactId ?? NullIfEmpty(reservation.ContactIds.FirstOrDefault()),
            ExpiresOn = DateTimeOffset.UtcNow.Add(PaymentLinkLifetime),
            CreatedBy = createdBy
        });
        return (pages.RequestUrl + "?token=" + Uri.EscapeDataString(link.Token), link.Token);
    }

    /// <summary>
    /// The organization's pay-request and pay-response pages: the office's row, the organization's row, or RentAll's own
    /// (system default). Relative URLs are RentAll pages, resolved against NumberSettings:PaymentPagesBaseUrl.
    /// </summary>
    public async Task<(string RequestUrl, string ResponseUrl)> GetPaymentPagesAsync(Guid organizationId, int officeId)
    {
        var page = await _accountingRepository.GetPaymentPageByOfficeIdAsync(organizationId, officeId)
            ?? throw new InvalidOperationException(PaymentGatewayConstants.SetupErrorMessage, new InvalidOperationException("No payment pages are set up (Accounting.PaymentPage has no system default)."));

        string Resolve(string url)
        {
            url = url.Trim();
            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return url.TrimEnd('/');
            var baseUrl = _numberSettings.PaymentPagesBaseUrl?.Trim().TrimEnd('/');
            if (string.IsNullOrWhiteSpace(baseUrl))
                throw new InvalidOperationException(PaymentGatewayConstants.SetupErrorMessage, new InvalidOperationException("NumberSettings:PaymentPagesBaseUrl is not set, so RentAll's payment pages have no address."));
            return baseUrl + "/" + url.TrimStart('/').TrimEnd('/');
        }

        return (Resolve(page.RequestPageUrl), Resolve(page.ResponsePageUrl));
    }
    #endregion

    #region Payment Emails
    /// <summary>Creates the payment link and emails the Payment Request template to the payer (see GetPayerContactAsync).</summary>
    public async Task<PaymentRequestEmailOutcome> SendPaymentRequestEmailAsync(Reservation reservation, Guid? payerContactId, bool isContactOnly, Guid currentUser)
    {
        // The organization's SendGrid template, set in Settings > Email > SendGrid Templates.
        var storedTemplate = await _emailRepository.GetEmailTemplateByNameAsync(reservation.OrganizationId, reservation.OfficeId, EmailTemplateNames.PaymentRequest);
        var templateId = storedTemplate?.TemplateId?.Trim();
        if (string.IsNullOrWhiteSpace(templateId))
            return new PaymentRequestEmailOutcome { ErrorMessage = "No Payment Request template is set. Please add its SendGrid template ID in Settings > Email > SendGrid Templates." };

        var organization = await _organizationRepository.GetOrganizationByIdAsync(reservation.OrganizationId);
        if (organization == null)
            return new PaymentRequestEmailOutcome { NotFoundMessage = "Organization not found" };

        var office = await _organizationRepository.GetOfficeByIdAsync(reservation.OfficeId, reservation.OrganizationId);
        var referenceNo = office?.UseExternalRefNo == true ? reservation.ExternalRefNo : reservation.ReservationCode;
        if (string.IsNullOrWhiteSpace(referenceNo))
            return new PaymentRequestEmailOutcome { ErrorMessage = office?.UseExternalRefNo == true ? "This reservation does not have an external reference number." : "Reservation code is required." };

        var contact = await GetPayerContactAsync(reservation, payerContactId);

        var toEmail = contact?.Email?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(toEmail))
            return new PaymentRequestEmailOutcome { ErrorMessage = "The tenant does not have an email address. Please add one and try again." };

        var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(reservation.OrganizationId, reservation.OfficeId);
        var (paymentUrl, validationToken) = await CreatePaymentLinkAsync(reservation, payerContactId, isContactOnly, currentUser);
        var payerName = PayerName(contact, reservation);
        var toName = string.Join(' ', new[] { payerName.First, payerName.Last }.Where(part => !string.IsNullOrWhiteSpace(part))).Trim();
        if (string.IsNullOrWhiteSpace(toName))
            toName = (reservation.TenantName ?? reservation.ContactName ?? toEmail).Trim();
        var salutationName = toName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? toName;
        var address = AccountingOfficeAddress(accountingOffice);
        // The staff member who clicked Send Payment Email signs it.
        var sender = await _userRepository.GetUserByIdAsync(currentUser);
        var senderName = string.Join(' ', new[] { sender?.FirstName, sender?.LastName }.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part!.Trim()));

        var email = new Email
        {
            OrganizationId = reservation.OrganizationId,
            OfficeId = reservation.OfficeId,
            OfficeName = office?.Name,
            PropertyId = isContactOnly ? null : reservation.PropertyId,
            ReservationId = isContactOnly ? null : reservation.ReservationId,
            // Sent from the logged-in user, like every other email they send from RentAll.
            FromRecipient = EmailAddress.Create(sender?.Email?.Trim() ?? string.Empty, senderName),
            ToRecipients = [EmailAddress.Create(toEmail, toName)],
            Subject = "Your Payment Details Are Needed",
            PlainTextContent = string.Empty,
            HtmlContent = $"Payment request sent with SendGrid template {templateId}. PaymentUrl={paymentUrl}",
            TemplateId = templateId,
            TemplateData = new Dictionary<string, object?>
            {
                ["salutationName"] = salutationName,
                ["senderName"] = senderName,
                ["companyName"] = organization.Name ?? string.Empty,
                ["companyOffice"] = string.Join(' ', new[] { organization.Name, office?.Name }.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part!.Trim())),
                ["displayName"] = organization.DisplayName?.Trim() ?? string.Empty,
                ["reservationCode"] = isContactOnly ? string.Empty : referenceNo.Trim(),
                ["paymentUrl"] = paymentUrl,
                ["validationToken"] = validationToken,
                ["accountingPhone"] = FormatPhone(accountingOffice?.Phone),
                ["accountingOfficeAddressSingleLine"] = address,
                ["logoUrl"] = _fileService.GetPublicOfficeLogoUrl(reservation.OrganizationId, office?.Name, office?.LogoPath)
            },
            EmailType = EmailType.PaymentRequest,
            EmailStatus = EmailStatus.Attempting,
            CreatedBy = currentUser
        };

        if (string.IsNullOrWhiteSpace(email.FromRecipient.Email))
            email.FromRecipient = EmailAddress.Create(_sendGridSettings.FromEmail, _sendGridSettings.FromName);

        var result = await _emailManager.SendEmail(organization.GetSendGridKeyVaultSecretName(), email);
        return new PaymentRequestEmailOutcome { PaymentUrl = paymentUrl, EmailStatus = result.EmailStatus, LastError = result.LastError };
    }

    /// <summary>
    /// Emails the tenant the Payment Received template once their card is saved through a payment link. Throws when the
    /// template is missing, the payer has no email address, or the send fails; the caller logs it and carries on.
    /// </summary>
    public async Task SendPaymentReceivedEmailAsync(PaymentLink link, Reservation reservation, Organization organization, Guid? payerContactId, bool isContactOnly)
    {
        var storedTemplate = await _emailRepository.GetEmailTemplateByNameAsync(reservation.OrganizationId, reservation.OfficeId, EmailTemplateNames.PaymentReceived);
        var templateId = storedTemplate?.TemplateId?.Trim();
        if (string.IsNullOrWhiteSpace(templateId))
            throw new InvalidOperationException("No Payment Received template is set. Please add its SendGrid template ID in Settings > Email > SendGrid Templates.");

        var office = await _organizationRepository.GetOfficeByIdAsync(reservation.OfficeId, reservation.OrganizationId);
        var referenceNo = office?.UseExternalRefNo == true ? reservation.ExternalRefNo : reservation.ReservationCode;
        var contact = await GetPayerContactAsync(reservation, payerContactId);

        var toEmail = contact?.Email?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(toEmail))
            throw new InvalidOperationException("The tenant does not have an email address, so the Payment Received email was not sent.");

        var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(reservation.OrganizationId, reservation.OfficeId);
        var payerName = PayerName(contact, reservation);
        var toName = string.Join(' ', new[] { payerName.First, payerName.Last }.Where(part => !string.IsNullOrWhiteSpace(part))).Trim();
        if (string.IsNullOrWhiteSpace(toName))
            toName = (reservation.TenantName ?? reservation.ContactName ?? toEmail).Trim();
        var salutationName = toName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? toName;

        var email = new Email
        {
            OrganizationId = reservation.OrganizationId,
            OfficeId = reservation.OfficeId,
            OfficeName = office?.Name,
            PropertyId = isContactOnly ? null : reservation.PropertyId,
            ReservationId = isContactOnly ? null : reservation.ReservationId,
            FromRecipient = EmailAddress.Create(_sendGridSettings.FromEmail, _sendGridSettings.FromName),
            ToRecipients = [EmailAddress.Create(toEmail, toName)],
            Subject = "Payment Information Received",
            PlainTextContent = string.Empty,
            HtmlContent = $"Payment received sent with SendGrid template {templateId}.",
            TemplateId = templateId,
            TemplateData = new Dictionary<string, object?>
            {
                ["salutationName"] = salutationName,
                ["companyName"] = organization.Name ?? string.Empty,
                ["companyOffice"] = string.Join(' ', new[] { organization.Name, office?.Name }.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part!.Trim())),
                ["displayName"] = organization.DisplayName?.Trim() ?? string.Empty,
                ["reservationCode"] = isContactOnly ? string.Empty : referenceNo?.Trim() ?? string.Empty,
                ["validationToken"] = link.Token,
                ["accountingPhone"] = FormatPhone(accountingOffice?.Phone),
                ["accountingOfficeAddressSingleLine"] = AccountingOfficeAddress(accountingOffice),
                ["logoUrl"] = _fileService.GetPublicOfficeLogoUrl(reservation.OrganizationId, office?.Name, office?.LogoPath)
            },
            EmailType = EmailType.PaymentReceived,
            EmailStatus = EmailStatus.Attempting,
            CreatedBy = link.CreatedBy
        };

        var result = await _emailManager.SendEmail(organization.GetSendGridKeyVaultSecretName(), email);
        if (result.EmailStatus == EmailStatus.Failed)
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(result.LastError) ? "Payment Received email failed." : result.LastError);
    }
    #endregion

    #region Payer
    /// <summary>
    /// Who is paying: the payment link's contact when it has one (Tenant Incidentals tenant), otherwise the reservation's
    /// first contact. Used for the email, the card / bank form, and where the card or bank account is saved.
    /// </summary>
    public async Task<Contact?> GetPayerContactAsync(Reservation reservation, Guid? payerContactId)
    {
        var contactId = payerContactId is Guid payerId && payerId != Guid.Empty
            ? payerId
            : reservation.ContactIds.FirstOrDefault();
        if (contactId == Guid.Empty)
            return null;
        var contact = await _contactRepository.GetContactByIdAsync(contactId);
        return contact != null && contact.OrganizationId == reservation.OrganizationId ? contact : null;
    }

    public static (string First, string Last) PayerName(Contact? contact, Reservation reservation)
    {
        var first = contact?.FirstName?.Trim() ?? string.Empty;
        var last = contact?.LastName?.Trim() ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(first) || !string.IsNullOrWhiteSpace(last))
            return (first, last);

        var name = (contact?.FullName ?? reservation.TenantName ?? reservation.ContactName ?? string.Empty).Trim();
        var space = name.IndexOf(' ');
        if (space < 0)
            return (name, string.Empty);
        return (name[..space], name[(space + 1)..].Trim());
    }

    private static Guid? NullIfEmpty(Guid value) => value == Guid.Empty ? null : value;

    private static string AccountingOfficeAddress(AccountingOffice? accountingOffice)
    {
        if (accountingOffice == null)
            return string.Empty;

        var cityState = string.Join(", ", new[] { accountingOffice.City, accountingOffice.State }.Where(part => !string.IsNullOrWhiteSpace(part)));
        return string.Join(' ', new[]
        {
            accountingOffice.Address1,
            accountingOffice.Address2,
            accountingOffice.Suite,
            cityState,
            accountingOffice.Zip
        }.Select(part => part?.Trim()).Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    /// <summary>
    /// Matches UI FormatterService.phoneNumber: US 10-digit as (XXX) XXX-XXXX; otherwise original.
    /// </summary>
    private static string FormatPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return string.Empty;

        var trimmed = phone.Trim();
        if (trimmed.StartsWith('+'))
        {
            var internationalDigits = new string(trimmed.Where(char.IsDigit).ToArray());
            if (!(internationalDigits.Length == 11 && internationalDigits.StartsWith('1')))
                return phone;
        }

        var digits = new string(trimmed.Where(char.IsDigit).ToArray());
        if (digits.Length == 11 && digits.StartsWith('1'))
            digits = digits[1..];

        if (digits.Length == 10)
            return $"({digits[..3]}) {digits[3..6]}-{digits[6..]}";

        return phone;
    }
    #endregion
}
