namespace RentAll.Domain.Configuration;

/// <summary>
/// Development-only Azure Blob Storage sign-in (User Secrets, section DevelopmentBlobAuth): the rentall-identity-dev service principal
/// and the thumbprint of its certificate in the Windows CurrentUser\My store. Not used by Staging or Production.
/// </summary>
public class DevelopmentBlobAuthSettings
{
    public const string SectionName = "DevelopmentBlobAuth";

    public string? TenantId { get; set; }
    public string? ClientId { get; set; }
    public string? CertificateThumbprint { get; set; }
}
