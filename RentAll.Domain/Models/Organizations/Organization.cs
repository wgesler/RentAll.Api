using RentAll.Domain.Enums;
using RentAll.Domain.Models.Common;

namespace RentAll.Domain.Models;

public class Organization
{
    public Guid OrganizationId { get; set; }
    public string OrganizationCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public OrganizationType OrganizationType { get; set; }
    public string Address1 { get; set; } = string.Empty;
    public string? Address2 { get; set; }
    public string? Suite { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Zip { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? Fax { get; set; }
    public string? ContactName { get; set; }
    public string? ContactEmail { get; set; }
    public string? Website { get; set; }
    public string Domain { get; set; } = string.Empty;
    public string? LogoPath { get; set; }
    public FileDetails? FileDetails { get; set; }
    public bool IsInternational { get; set; }
    public int CurrentInvoiceNo { get; set; }
    public string? SendGridName { get; set; }
    public string? SuffixKeyName { get; set; }
    public bool IsActive { get; set; }
    public bool IsDemo { get; set; }
    public bool SingleOffice { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset ModifiedOn { get; set; }
    public Guid ModifiedBy { get; set; }

    public string? GetKeyVaultSecretName(string prefix)
    {
        return GetKeyVaultSecretName(prefix, SuffixKeyName);
    }

    public string? GetKeyVaultSecretName(string prefix, string? suffix)
    {
        if (string.IsNullOrWhiteSpace(suffix))
            return null;

        return prefix + suffix.Trim();
    }

    public string? GetSendGridKeyVaultSecretName() => GetKeyVaultSecretName("sendgrid-api-key--");

    // Number credentials are per organization and office (number-acct-code--{suffix}--{StoragePathBuilder.OfficeKeyVaultName}); the Merchant ID is per office.
    public string? GetNumberAcctCodeKeyVaultSecretName(string? officeKeyVaultName) => GetNumberKeyVaultSecretName("number-acct-code--", officeKeyVaultName);

    public string? GetNumberTokenKeyVaultSecretName(string? officeKeyVaultName) => GetNumberKeyVaultSecretName("number-token--", officeKeyVaultName);

    private string? GetNumberKeyVaultSecretName(string prefix, string? officeKeyVaultName)
    {
        var secretName = GetKeyVaultSecretName(prefix);
        if (secretName == null || string.IsNullOrWhiteSpace(officeKeyVaultName))
            return null;

        return secretName + "--" + officeKeyVaultName;
    }

    public string? GetExternalPropertyKeyVaultSecretName() => GetKeyVaultSecretName("external-property-api-key--");

    public string? GetExternalLeadKeyVaultSecretName() => GetKeyVaultSecretName("external-lead-api-key--");

    public string? GetExternalTicketKeyVaultSecretName() => GetKeyVaultSecretName("external-ticket-api-key--");
}
