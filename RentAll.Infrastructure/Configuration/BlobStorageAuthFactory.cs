using Azure.Core;
using Azure.Identity;
using Azure.Storage.Blobs;
using RentAll.Domain.Configuration;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace RentAll.Infrastructure.Configuration;

/// <summary>How the API signs in to Azure Blob Storage: a connection string, or a token credential for the account address.</summary>
public sealed record BlobStorageAuth(string? ConnectionString, Uri? BlobUri, TokenCredential? Credential)
{
    public BlobServiceClient CreateClient()
        => ConnectionString != null ? new BlobServiceClient(ConnectionString) : new BlobServiceClient(BlobUri!, Credential!);
}

/// <summary>
/// Picks the Azure Blob Storage sign-in.
/// Development: the rentall-identity-dev certificate only (ClientCertificateCredential). No connection string, no DefaultAzureCredential;
/// a missing or unusable setting or certificate stops startup with a message naming it.
/// Every other environment: unchanged (connection string when set, otherwise DefaultAzureCredential).
/// </summary>
public static class BlobStorageAuthFactory
{
    #region Resolve
    public static BlobStorageAuth Resolve(bool isDevelopment, string? connectionString, string? baseUrl, string? accountName, DevelopmentBlobAuthSettings? developmentAuth)
        => Resolve(isDevelopment, connectionString, baseUrl, accountName, developmentAuth, FindInCurrentUserStore, DateTimeOffset.Now);

    public static BlobStorageAuth Resolve(
        bool isDevelopment,
        string? connectionString,
        string? baseUrl,
        string? accountName,
        DevelopmentBlobAuthSettings? developmentAuth,
        Func<string, X509Certificate2?> findCertificate,
        DateTimeOffset now)
    {
        if (isDevelopment)
            return new BlobStorageAuth(null, BuildBlobUri(baseUrl, accountName), CreateDevelopmentCredential(developmentAuth, findCertificate, now));

        // Staging and Production: exactly as before.
        if (!string.IsNullOrWhiteSpace(connectionString))
            return new BlobStorageAuth(connectionString, null, null);

        return new BlobStorageAuth(null, BuildBlobUri(baseUrl, accountName), new DefaultAzureCredential());
    }
    #endregion

    #region Development Certificate
    public static ClientCertificateCredential CreateDevelopmentCredential(DevelopmentBlobAuthSettings? settings, Func<string, X509Certificate2?> findCertificate, DateTimeOffset now)
    {
        var tenantId = RequireSetting(settings?.TenantId, nameof(DevelopmentBlobAuthSettings.TenantId));
        var clientId = RequireSetting(settings?.ClientId, nameof(DevelopmentBlobAuthSettings.ClientId));
        var thumbprint = NormalizeThumbprint(RequireSetting(settings?.CertificateThumbprint, nameof(DevelopmentBlobAuthSettings.CertificateThumbprint)));
        if (thumbprint.Length != 40)
            throw ConfigurationError($"{DevelopmentBlobAuthSettings.SectionName}:CertificateThumbprint must be the certificate's 40-character thumbprint.");

        var certificate = findCertificate(thumbprint)
            ?? throw ConfigurationError($"The certificate {thumbprint} was not found in CurrentUser\\My. Install it for the Windows user running the API.");
        if (!certificate.HasPrivateKey)
            throw ConfigurationError($"The certificate {thumbprint} in CurrentUser\\My has no private key. Re-import it with its private key.");

        var localNow = now.LocalDateTime;
        if (localNow < certificate.NotBefore)
            throw ConfigurationError($"The certificate {thumbprint} is not valid until {certificate.NotBefore:yyyy-MM-dd HH:mm}.");
        if (localNow > certificate.NotAfter)
            throw ConfigurationError($"The certificate {thumbprint} expired on {certificate.NotAfter:yyyy-MM-dd HH:mm}. Install a renewed certificate and update the thumbprint.");

        return new ClientCertificateCredential(tenantId, clientId, certificate);
    }

    // Copying a thumbprint from the Windows certificate dialog can bring spaces and an invisible mark: keep the hex digits only.
    public static string NormalizeThumbprint(string? thumbprint)
        => new string((thumbprint ?? string.Empty).Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant();

    public static X509Certificate2? FindInCurrentUserStore(string thumbprint)
    {
        try
        {
            using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
            store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
            var found = store.Certificates.Find(X509FindType.FindByThumbprint, thumbprint, validOnly: false);
            for (var i = 1; i < found.Count; i++)
                found[i].Dispose();
            return found.Count > 0 ? found[0] : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
    #endregion

    #region Utility
    private static Uri BuildBlobUri(string? baseUrl, string? accountName)
    {
        // Extract account name from BaseUrl if not explicitly provided
        if (string.IsNullOrWhiteSpace(accountName) && !string.IsNullOrWhiteSpace(baseUrl))
            accountName = new Uri(baseUrl).Host.Split('.')[0];

        if (string.IsNullOrWhiteSpace(accountName))
            throw new InvalidOperationException("AzureBlobAccountName or AzureBlobBaseUrl is required when using managed identity.");

        return new Uri($"https://{accountName}.blob.core.windows.net");
    }

    private static string RequireSetting(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw ConfigurationError($"{DevelopmentBlobAuthSettings.SectionName}:{name} is not set. Add it to the RentAll.Api User Secrets.");
        return value.Trim();
    }

    private static InvalidOperationException ConfigurationError(string message)
        => new($"Development Azure Blob Storage sign-in: {message}");
    #endregion
}
