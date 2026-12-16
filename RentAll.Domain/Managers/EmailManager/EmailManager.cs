using Microsoft.Extensions.Options;
using RentAll.Domain.Configuration;
using RentAll.Domain.Constants;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Common;

namespace RentAll.Domain.Managers;

public class EmailManager : IEmailManager
{
    private const int MaxRetryAttempts = 3;

    private readonly IEmailRepository _emailRepository;
    private readonly IEmailService _emailService;
    private readonly IFileService _fileService;
    private readonly IDocumentRepository _documentRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly AppSettings _appSettings;

    public EmailManager(
        IEmailRepository emailRepository,
        IEmailService emailService,
        IFileService fileService,
        IDocumentRepository documentRepository,
        IOrganizationRepository organziationRepository,
        IOptions<AppSettings> appSettings)
    {
        _emailRepository = emailRepository;
        _emailService = emailService;
        _fileService = fileService;
        _documentRepository = documentRepository;
        _organizationRepository = organziationRepository;
        _appSettings = appSettings.Value;
    }

    public async Task<Email> SendEmail(string? sendGridName, Email email)
    {
        ApplySystemUserOutboundSender(email);

        // Translate the email into SendGrid format
        var originalEmailMessage = email.ToEmailMessage();

        // Get the officeName for blob storage pathing. If it's not provided, attempt to look it up based on the officeId.
        var office = await _organizationRepository.GetOfficeByIdAsync(email.OfficeId, email.OrganizationId);
        var officeName = email.OfficeName ?? office?.Name;

        // Persist primary + additional attachments in blob storage / Documents, and send all of them.
        var attachmentNames = new List<string>();
        if (email.FileDetails != null)
        {
            var primaryDocumentType = email.DocumentType == DocumentType.Other ? DocumentType.Attachments : email.DocumentType;
            var createdDocument = await SaveEmailAttachmentDocumentAsync(email, officeName, email.FileDetails, primaryDocumentType);
            email.DocumentId = createdDocument.DocumentId;
            email.AttachmentPath = createdDocument.DocumentPath;
            attachmentNames.Add(email.FileDetails.FileName);
        }

        foreach (var additionalFile in email.AdditionalFileDetails ?? [])
        {
            if (additionalFile == null || string.IsNullOrWhiteSpace(additionalFile.FileName))
                continue;

            // Extra user-picked files stay generic attachments.
            await SaveEmailAttachmentDocumentAsync(email, officeName, additionalFile, DocumentType.Attachments);
            attachmentNames.Add(additionalFile.FileName);
        }

        if (attachmentNames.Count > 0)
            email.AttachmentName = string.Join("; ", attachmentNames);

        // Save this email in our database
        var createdEmail = await _emailRepository.CreateEmailAsync(email);
        if (createdEmail.EmailStatus != EmailStatus.Attempting)
            return createdEmail;

        // Preserve actor for audit updates
        var modifiedBy = createdEmail.CreatedBy != Guid.Empty ? createdEmail.CreatedBy : email.CreatedBy;
        var currentEmail = createdEmail;

        for (var attempt = 1; attempt <= MaxRetryAttempts; attempt++)
        {
            currentEmail.EmailStatus = EmailStatus.Attempting;
            currentEmail.AttemptCount = attempt;
            currentEmail.LastAttemptedOn = DateTimeOffset.UtcNow;
            currentEmail.LastError = $"Attempt {attempt} of {MaxRetryAttempts}";
            currentEmail.ModifiedBy = modifiedBy;
            currentEmail = await _emailRepository.UpdateEmailByIdAsync(currentEmail);

            try
            {
                await _emailService.SendEmailAsync(sendGridName, originalEmailMessage);
                currentEmail.EmailStatus = EmailStatus.Succeeded;
                currentEmail.SentOn = DateTimeOffset.UtcNow;
                currentEmail.LastError = "Accepted by SendGrid.";
                currentEmail.ModifiedBy = modifiedBy;
                return await _emailRepository.UpdateEmailByIdAsync(currentEmail);
            }
            catch (Exception ex)
            {
                currentEmail.EmailStatus = EmailStatus.Failed;
                currentEmail.LastError = ex.Message;
                currentEmail.ModifiedBy = modifiedBy;
                currentEmail = await _emailRepository.UpdateEmailByIdAsync(currentEmail);

                if (!IsUnreachable(ex) || attempt >= MaxRetryAttempts)
                    return currentEmail;

                await Task.Delay(TimeSpan.FromSeconds(attempt));
            }
        }

        return currentEmail;
    }

    public async Task AlertTicketListeners(Ticket ticket)
    {
        if (ticket.TicketId == Guid.Empty || ticket.OrganizationId == Guid.Empty)
            return;

        var alerts = await _emailRepository.GetAlertsByTicketIdAsync(ticket.TicketId, ticket.OrganizationId);
        var alertList = alerts?.ToList() ?? [];
        if (alertList.Count == 0)
            return;

        var organization = await _organizationRepository.GetOrganizationByIdAsync(ticket.OrganizationId);
        var sendGridName = organization?.GetSendGridKeyVaultSecretName();
        var mostRecentNote = GetMostRecentNote(ticket);
        var assignee = string.IsNullOrWhiteSpace(ticket.Assignee) ? "Unassigned" : ticket.Assignee.Trim();
        var ticketState = FormatTicketState(ticket.TicketStateType);
        var ticketCode = string.IsNullOrWhiteSpace(ticket.TicketCode) ? "N/A" : ticket.TicketCode.Trim();
        var ticketTitle = string.IsNullOrWhiteSpace(ticket.Title) ? "N/A" : ticket.Title.Trim();
        var ticketDescription = string.IsNullOrWhiteSpace(ticket.Description) ? "N/A" : ticket.Description.Trim();
        var propertyCode = string.IsNullOrWhiteSpace(ticket.PropertyCode) ? "N/A" : ticket.PropertyCode.Trim();
        var reservationCode = string.IsNullOrWhiteSpace(ticket.ReservationCode) ? "N/A" : ticket.ReservationCode.Trim();
        var actor = ticket.ModifiedBy != Guid.Empty ? ticket.ModifiedBy : ticket.CreatedBy;

        var plainTextContent =
            "Ticket has been updated.\n\n" +
            $"Ticket Code: {ticketCode}\n" +
            $"Title: {ticketTitle}\n" +
            $"Description: {ticketDescription}\n" +
            $"Property: {propertyCode}\n" +
            $"Reservation: {reservationCode}\n" +
            $"Current Assignee: {assignee}\n" +
            $"Current State: {ticketState}\n" +
            $"Most recent Note: {mostRecentNote}";

        var htmlContent =
            "<p>Ticket has been updated.</p>" +
            $"<p><strong>Ticket Code:</strong> {EscapeHtml(ticketCode)}<br>" +
            $"<strong>Title:</strong> {EscapeHtml(ticketTitle)}<br>" +
            $"<strong>Description:</strong> {EscapeHtml(ticketDescription)}<br>" +
            $"<strong>Property:</strong> {EscapeHtml(propertyCode)}<br>" +
            $"<strong>Reservation:</strong> {EscapeHtml(reservationCode)}<br>" +
            $"<strong>Current Assignee:</strong> {EscapeHtml(assignee)}<br>" +
            $"<strong>Current State:</strong> {EscapeHtml(ticketState)}<br>" +
            $"<strong>Most recent Note:</strong> {EscapeHtml(mostRecentNote)}</p>";

        foreach (var alert in alertList)
        {
            if ((alert.ToRecipients?.Count ?? 0) == 0)
                continue;

            var email = new Email
            {
                OrganizationId = ticket.OrganizationId,
                OfficeId = ticket.OfficeId,
                PropertyId = ticket.PropertyId,
                ReservationId = ticket.ReservationId,
                FromRecipient = alert.FromRecipient,
                ToRecipients = alert.ToRecipients ?? [],
                CcRecipients = alert.CcRecipients,
                BccRecipients = alert.BccRecipients,
                Subject = $"Ticket Update: {ticketCode}",
                PlainTextContent = plainTextContent,
                HtmlContent = htmlContent,
                EmailType = alert.EmailType,
                EmailStatus = EmailStatus.Attempting,
                CreatedBy = actor
            };

            await SendEmail(sendGridName, email);
            if (ticket.TicketStateType == TicketStateType.Closed)
                await _emailRepository.DeleteAlertByIdAsync(alert.AlertId, alert.OrganizationId);
        }
    }

    /// <summary>
    /// Same email the Reservation screen sends to the office's Email List for Reservations, for changes that don't come from the screen (external API).
    /// Only a new reservation or a changed arrival/departure date sends it, like the screen.
    /// </summary>
    public async Task SendReservationChangeNotificationAsync(Reservation reservation, bool isNewReservation, bool arrivalDateChanged, bool departureDateChanged)
    {
        if (!isNewReservation && !arrivalDateChanged && !departureDateChanged)
            return;

        var office = await _organizationRepository.GetOfficeByIdAsync(reservation.OfficeId, reservation.OrganizationId);
        var toRecipients = (office?.EmailListForReservations ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(e => EmailAddress.Create(e, null)).ToList();
        if (toRecipients.Count == 0)
            return;

        var reason = isNewReservation ? "A new reservation was created."
            : arrivalDateChanged && departureDateChanged ? "Reservation arrival and departure dates were updated."
            : arrivalDateChanged ? "Reservation arrival date was updated."
            : "Reservation departure date was updated.";
        var name = !string.IsNullOrWhiteSpace(reservation.ContactName) ? reservation.ContactName.Trim() : (reservation.TenantName ?? string.Empty).Trim();
        var label = string.IsNullOrWhiteSpace(name) ? reservation.ReservationCode : $"{reservation.ReservationCode}: {name}";
        var arrival = $"{reservation.ArrivalDate.Month}/{reservation.ArrivalDate.Day}/{reservation.ArrivalDate.Year}";
        var departure = $"{reservation.DepartureDate.Month}/{reservation.DepartureDate.Day}/{reservation.DepartureDate.Year}";
        var status = System.Text.RegularExpressions.Regex.Replace(reservation.ReservationStatus.ToString(), "(?<=[a-z])(?=[A-Z])", " ");
        var url = $"{(_appSettings.PublicAppBaseUrl ?? string.Empty).Trim().TrimEnd('/')}/auth/reservations/{reservation.ReservationId}";

        var email = new Email
        {
            OrganizationId = reservation.OrganizationId,
            OfficeId = reservation.OfficeId,
            PropertyId = reservation.PropertyId,
            ReservationId = reservation.ReservationId,
            FromRecipient = EmailAddress.Create(SystemConstants.SystemUserOutboundEmail, SystemConstants.SystemUserOutboundName),
            ToRecipients = toRecipients,
            CcRecipients = [],
            BccRecipients = [],
            Subject = $"Reservation Update: {label}",
            PlainTextContent = $"{reason}\n\nPropertyCode: {reservation.PropertyCode}\nReservation: {label}\nArrival Date: {arrival}\nDeparture Date: {departure}\nReservation Status: {status}\nLink: {url}",
            HtmlContent = $"<p>{reason}</p><p><strong>PropertyCode:</strong> {EscapeHtml(reservation.PropertyCode)}<br><strong>Reservation:</strong> {EscapeHtml(label)}<br><strong>Arrival Date:</strong> {arrival}<br><strong>Departure Date:</strong> {departure}<br><strong>Reservation Status:</strong> {status}</p><p><a href=\"{url}\">{url}</a></p>",
            EmailType = EmailType.Reservation,
            EmailStatus = EmailStatus.Attempting,
            CreatedBy = SystemConstants.SystemUserId
        };

        var organization = await _organizationRepository.GetOrganizationByIdAsync(reservation.OrganizationId);
        await SendEmail(organization?.GetSendGridKeyVaultSecretName(), email);
    }

    private static void ApplySystemUserOutboundSender(Email email)
    {
        if (email.CreatedBy != SystemConstants.SystemUserId)
            return;

        email.FromRecipient = EmailAddress.Create(SystemConstants.SystemUserOutboundEmail, SystemConstants.SystemUserOutboundName);
        email.PlainTextContent = ReplaceSystemUserSenderText(email.PlainTextContent);
        email.HtmlContent = ReplaceSystemUserSenderText(email.HtmlContent);
    }

    private static string ReplaceSystemUserSenderText(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return value ?? string.Empty;

        value = value.Replace(SystemConstants.SystemUserAccountName, SystemConstants.SystemUserOutboundName, StringComparison.Ordinal);
        value = value.Replace(SystemConstants.SystemUserAccountEmail, SystemConstants.SystemUserOutboundEmail, StringComparison.OrdinalIgnoreCase);
        return value;
    }

    private async Task<Document> SaveEmailAttachmentDocumentAsync(
        Email email,
        string? officeName,
        FileDetails fileDetails,
        DocumentType documentType)
    {
        var fileContent = ResolveAttachmentBase64(fileDetails);
        var contentType = string.IsNullOrWhiteSpace(fileDetails.ContentType) ? "application/octet-stream" : fileDetails.ContentType;
        var documentPath = await _fileService.SaveDocumentAsync(email.OrganizationId, officeName, fileContent, fileDetails.FileName, contentType, documentType);

        try
        {
            return await _documentRepository.CreateAsync(new Document
            {
                OrganizationId = email.OrganizationId,
                OfficeId = email.OfficeId,
                PropertyId = email.PropertyId,
                ReservationId = email.ReservationId,
                DocumentType = documentType,
                FileName = Path.GetFileNameWithoutExtension(fileDetails.FileName),
                FileExtension = Path.GetExtension(fileDetails.FileName),
                ContentType = contentType,
                DocumentPath = documentPath,
                CreatedBy = email.CreatedBy
            });
        }
        catch
        {
            // Best effort cleanup so we don't leave orphaned blobs when metadata create fails.
            await _fileService.DeleteDocumentAsync(email.OrganizationId, officeName, documentPath);
            throw;
        }
    }

    private static string ResolveAttachmentBase64(FileDetails fileDetails)
    {
        var base64File = fileDetails.File;
        if (string.IsNullOrWhiteSpace(base64File) && !string.IsNullOrWhiteSpace(fileDetails.DataUrl))
            base64File = fileDetails.DataUrl;

        if (!string.IsNullOrWhiteSpace(base64File) && base64File.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            var commaIndex = base64File.IndexOf(',');
            base64File = commaIndex >= 0 ? base64File[(commaIndex + 1)..] : string.Empty;
        }

        if (string.IsNullOrWhiteSpace(base64File))
            throw new InvalidOperationException($"Attachment '{fileDetails.FileName}' is missing file content.");

        return base64File;
    }

    private static bool IsUnreachable(Exception ex)
    {
        var current = ex;
        while (current != null)
        {
            if (current is HttpRequestException || current is TaskCanceledException || current is TimeoutException)
                return true;

            current = current.InnerException!;
        }

        return false;
    }

    private static string GetMostRecentNote(Ticket ticket)
    {
        var latest = (ticket.Notes ?? [])
            .OrderByDescending(note => note.ModifiedOn)
            .ThenByDescending(note => note.CreatedOn)
            .FirstOrDefault();
        return string.IsNullOrWhiteSpace(latest?.Note) ? "N/A" : latest.Note.Trim();
    }

    private static string FormatTicketState(TicketStateType state)
    {
        return state switch
        {
            TicketStateType.InProgress => "In Progress",
            TicketStateType.InReview => "In Review",
            TicketStateType.WorkComplete => "Work Complete",
            _ => state.ToString()
        };
    }

    private static string EscapeHtml(string value)
    {
        return value
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal)
            .Replace("'", "&#39;", StringComparison.Ordinal);
    }
}
