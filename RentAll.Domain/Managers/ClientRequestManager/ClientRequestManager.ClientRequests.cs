using RentAll.Domain.Constants;
using RentAll.Domain.Enums;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Common;
using System.Net;

namespace RentAll.Domain.Managers;

public partial class ClientRequestManager
{
    #region Client Requests
    /// <summary>Saves the logo (RentAll Exchange organization, global office, logos), saves the request, then emails RentAll. NotificationSent is false when the email could not be sent; the request is saved either way.</summary>
    public async Task<(ClientRequest ClientRequest, bool NotificationSent)> SubmitClientRequestAsync(ClientRequest clientRequest, FileDetails? logo, string? notificationEmail)
    {
        clientRequest.LogoPath = await _fileAttachmentHelper.SaveImageIfPresentAsync(SystemConstants.SystemOrganizationId, null, logo, ImageType.Logos);
        var created = await _organizationRepository.CreateClientRequestAsync(clientRequest);
        var notificationSent = await TrySendClientRequestNotificationAsync(created, notificationEmail);
        return (created, notificationSent);
    }

    public async Task<IReadOnlyList<ClientRequest>> GetClientRequestsAsync()
    {
        return (await _organizationRepository.GetClientRequestsAsync()).ToList();
    }

    public async Task<ClientRequest?> GetClientRequestByIdAsync(Guid clientRequestId)
    {
        return await _organizationRepository.GetClientRequestByIdAsync(clientRequestId);
    }

    /// <summary>Super Admin corrections. A new logo replaces the old one; no logo keeps the current one.</summary>
    public async Task<ClientRequest?> UpdateClientRequestAsync(ClientRequest clientRequest, FileDetails? logo, Guid currentUser)
    {
        clientRequest.LogoPath = await _fileAttachmentHelper.SaveImageIfPresentAsync(SystemConstants.SystemOrganizationId, null, logo, ImageType.Logos);
        return await _organizationRepository.UpdateClientRequestAsync(clientRequest, currentUser);
    }

    /// <summary>Converted records the Organization the request became; New and Declined keep any Organization already recorded.</summary>
    public async Task<ClientRequest?> UpdateClientRequestStatusAsync(Guid clientRequestId, ClientRequestStatus clientRequestStatus, Guid? organizationId, Guid currentUser)
    {
        var organizationIdToSave = clientRequestStatus == ClientRequestStatus.Converted ? organizationId : null;
        return await _organizationRepository.UpdateClientRequestStatusAsync(clientRequestId, clientRequestStatus, organizationIdToSave, currentUser);
    }
    #endregion

    #region Notification
    // Sent to and from the RentAll Exchange contact address with the RentAll Exchange (system) organization's SendGrid key, like Contact Us.
    private async Task<bool> TrySendClientRequestNotificationAsync(ClientRequest clientRequest, string? notificationEmail)
    {
        var toEmail = notificationEmail?.Trim();
        if (string.IsNullOrWhiteSpace(toEmail))
            return false;

        try
        {
            var organization = await _organizationRepository.GetOrganizationByIdAsync(SystemConstants.SystemOrganizationId);
            var sendGridName = organization?.GetSendGridKeyVaultSecretName();
            if (string.IsNullOrWhiteSpace(sendGridName))
                return false;

            await _emailService.SendEmailAsync(sendGridName, BuildClientRequestNotification(clientRequest, toEmail));
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static EmailMessage BuildClientRequestNotification(ClientRequest clientRequest, string toEmail)
    {
        var address = clientRequest.IsInternational
            ? string.Join(", ", new[] { clientRequest.Address1, clientRequest.Address2 }.Where(part => !string.IsNullOrWhiteSpace(part)))
            : string.Join(", ", new[] { clientRequest.Address1, clientRequest.Address2, clientRequest.Suite, clientRequest.City, $"{clientRequest.State} {clientRequest.Zip}".Trim() }.Where(part => !string.IsNullOrWhiteSpace(part)));
        var features = clientRequest.FeatureTypes.Count == 0 ? "None" : string.Join(", ", clientRequest.FeatureTypes);
        var rows = new List<(string Label, string Value)>
        {
            ("Organization", clientRequest.Name),
            ("Display name", clientRequest.DisplayName ?? string.Empty),
            ("Type", clientRequest.OrganizationType.ToString()),
            ("Contact", $"{clientRequest.ContactFirstName} {clientRequest.ContactLastName}".Trim()),
            ("Email", clientRequest.ContactEmail),
            ("Contact phone", clientRequest.ContactPhone),
            ("Phone", clientRequest.Phone),
            ("Fax", clientRequest.Fax ?? string.Empty),
            ("Website", clientRequest.Website),
            ("Address", address),
            ("Properties", clientRequest.PropertyCount.ToString()),
            ("Offices", clientRequest.OfficeCount.ToString()),
            ("Features", features),
            ("Logo", string.IsNullOrWhiteSpace(clientRequest.LogoPath) ? "No" : "Yes")
        };

        var html = "<p>A Get Started form was submitted on rentallexchange.com. Review it under Client Requests.</p><p>"
            + string.Join("<br>", rows.Where(row => !string.IsNullOrWhiteSpace(row.Value)).Select(row => $"<strong>{row.Label}:</strong> {WebUtility.HtmlEncode(row.Value)}"))
            + "</p>";
        var text = "A Get Started form was submitted on rentallexchange.com. Review it under Client Requests.\n\n"
            + string.Join("\n", rows.Where(row => !string.IsNullOrWhiteSpace(row.Value)).Select(row => $"{row.Label}: {row.Value}"));

        return new EmailMessage
        {
            FromRecipient = new EmailAddress { Email = toEmail, Name = "RentAll Exchange Get Started" },
            ToRecipients = [new EmailAddress { Email = toEmail }],
            Subject = $"Get Started: {clientRequest.Name}",
            PlainTextContent = text,
            HtmlContent = html
        };
    }
    #endregion
}
