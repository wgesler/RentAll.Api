using Azure.Identity;
using Microsoft.Extensions.Configuration;
using RentAll.Domain.Configuration;
using RentAll.Infrastructure.Configuration;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace RentAll.Test;

/// <summary>
/// Development Azure Blob Storage signs in only with the rentall-identity-dev certificate: never a connection string or DefaultAzureCredential.
/// Staging and Production sign in exactly as before.
/// </summary>
public class BlobStorageAuthFactoryTests
{
    private const string BaseUrl = "https://rentallstorage.blob.core.windows.net";
    private const string FakeConnectionString = "DefaultEndpointsProtocol=https;AccountName=rentallstorage;AccountKey=bm90LWEtcmVhbC1rZXk=;EndpointSuffix=core.windows.net";
    private static readonly DateTimeOffset Now = DateTimeOffset.Now;

    #region Development
    [Fact]
    public void Development_ValidCertificate_UsesClientCertificateCredential()
    {
        using var certificate = CreateCertificate(Now.AddDays(-1), Now.AddDays(30));
        string? lookedUp = null;

        var auth = BlobStorageAuthFactory.Resolve(true, null, BaseUrl, null, Settings(certificate.Thumbprint), thumbprint => { lookedUp = thumbprint; return certificate; }, Now);

        Assert.IsType<ClientCertificateCredential>(auth.Credential);
        Assert.Null(auth.ConnectionString);
        Assert.Equal(new Uri(BaseUrl), auth.BlobUri);
        Assert.Equal(certificate.Thumbprint, lookedUp);
        Assert.Equal("rentallstorage", auth.CreateClient().AccountName);
    }

    [Fact]
    public void Development_ConnectionStringConfigured_IsNeverUsed()
    {
        using var certificate = CreateCertificate(Now.AddDays(-1), Now.AddDays(30));

        var auth = BlobStorageAuthFactory.Resolve(true, FakeConnectionString, BaseUrl, null, Settings(certificate.Thumbprint), _ => certificate, Now);

        Assert.Null(auth.ConnectionString);
        Assert.IsType<ClientCertificateCredential>(auth.Credential);
        Assert.False(auth.CreateClient().CanGenerateAccountSasUri);
    }

    [Theory]
    [InlineData(null, "client", "thumb", "TenantId")]
    [InlineData("tenant", " ", "thumb", "ClientId")]
    [InlineData("tenant", "client", "", "CertificateThumbprint")]
    public void Development_MissingSetting_FailsWithoutFallback(string? tenantId, string? clientId, string? thumbprint, string missing)
    {
        var settings = new DevelopmentBlobAuthSettings { TenantId = tenantId, ClientId = clientId, CertificateThumbprint = thumbprint };

        var error = Assert.Throws<InvalidOperationException>(() => BlobStorageAuthFactory.Resolve(true, FakeConnectionString, BaseUrl, null, settings, _ => null, Now));

        Assert.Contains($"DevelopmentBlobAuth:{missing} is not set", error.Message);
    }

    [Fact]
    public void Development_NoSettingsSection_FailsWithoutFallback()
    {
        var error = Assert.Throws<InvalidOperationException>(() => BlobStorageAuthFactory.Resolve(true, FakeConnectionString, BaseUrl, null, null, _ => null, Now));

        Assert.Contains("DevelopmentBlobAuth:TenantId is not set", error.Message);
    }

    [Fact]
    public void Development_BadThumbprint_Fails()
    {
        var error = Assert.Throws<InvalidOperationException>(() => BlobStorageAuthFactory.Resolve(true, null, BaseUrl, null, Settings("ABC123"), _ => null, Now));

        Assert.Contains("40-character thumbprint", error.Message);
    }

    [Fact]
    public void Development_CertificateNotInStore_Fails()
    {
        var error = Assert.Throws<InvalidOperationException>(() => BlobStorageAuthFactory.Resolve(true, FakeConnectionString, BaseUrl, null, Settings(new string('A', 40)), _ => null, Now));

        Assert.Contains("was not found in CurrentUser\\My", error.Message);
    }

    [Fact]
    public void Development_CertificateWithoutPrivateKey_Fails()
    {
        using var withKey = CreateCertificate(Now.AddDays(-1), Now.AddDays(30));
        using var publicOnly = new X509Certificate2(withKey.Export(X509ContentType.Cert));

        var error = Assert.Throws<InvalidOperationException>(() => BlobStorageAuthFactory.Resolve(true, null, BaseUrl, null, Settings(withKey.Thumbprint), _ => publicOnly, Now));

        Assert.Contains("has no private key", error.Message);
    }

    [Fact]
    public void Development_ExpiredCertificate_Fails()
    {
        using var certificate = CreateCertificate(Now.AddDays(-60), Now.AddDays(-1));

        var error = Assert.Throws<InvalidOperationException>(() => BlobStorageAuthFactory.Resolve(true, null, BaseUrl, null, Settings(certificate.Thumbprint), _ => certificate, Now));

        Assert.Contains("expired on", error.Message);
    }

    [Fact]
    public void Development_NotYetValidCertificate_Fails()
    {
        using var certificate = CreateCertificate(Now.AddDays(2), Now.AddDays(30));

        var error = Assert.Throws<InvalidOperationException>(() => BlobStorageAuthFactory.Resolve(true, null, BaseUrl, null, Settings(certificate.Thumbprint), _ => certificate, Now));

        Assert.Contains("is not valid until", error.Message);
    }

    [Fact]
    public void Development_ThumbprintCopiedFromWindowsDialog_IsCleanedUp()
    {
        using var certificate = CreateCertificate(Now.AddDays(-1), Now.AddDays(30));
        var copied = "\u200E" + string.Join(' ', certificate.Thumbprint.ToLowerInvariant().Chunk(2).Select(pair => new string(pair)));
        string? lookedUp = null;

        BlobStorageAuthFactory.Resolve(true, null, BaseUrl, null, Settings(copied), thumbprint => { lookedUp = thumbprint; return certificate; }, Now);

        Assert.Equal(certificate.Thumbprint, lookedUp);
    }

    [Fact]
    public void Development_SettingsBindFromUserSecretsKeys()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DevelopmentBlobAuth:TenantId"] = "tenant",
                ["DevelopmentBlobAuth:ClientId"] = "client",
                ["DevelopmentBlobAuth:CertificateThumbprint"] = "thumb"
            })
            .Build();

        var settings = configuration.GetSection(DevelopmentBlobAuthSettings.SectionName).Get<DevelopmentBlobAuthSettings>();

        Assert.Equal(("tenant", "client", "thumb"), (settings!.TenantId, settings.ClientId, settings.CertificateThumbprint));
    }
    #endregion

    #region Staging and Production: unchanged
    [Fact]
    public void NotDevelopment_ConnectionString_UsesConnectionString()
    {
        var auth = BlobStorageAuthFactory.Resolve(false, FakeConnectionString, BaseUrl, null, null, _ => throw new InvalidOperationException("No certificate lookup outside Development."), Now);

        Assert.Equal(FakeConnectionString, auth.ConnectionString);
        Assert.Null(auth.Credential);
    }

    [Fact]
    public void NotDevelopment_NoConnectionString_UsesDefaultAzureCredential()
    {
        var auth = BlobStorageAuthFactory.Resolve(false, "", BaseUrl, null, Settings(new string('A', 40)), _ => throw new InvalidOperationException("No certificate lookup outside Development."), Now);

        Assert.IsType<DefaultAzureCredential>(auth.Credential);
        Assert.Equal(new Uri(BaseUrl), auth.BlobUri);
    }

    [Fact]
    public void NotDevelopment_AccountNameWins_LikeBefore()
    {
        var auth = BlobStorageAuthFactory.Resolve(false, null, BaseUrl, "otheraccount", null, _ => null, Now);

        Assert.Equal(new Uri("https://otheraccount.blob.core.windows.net"), auth.BlobUri);
    }

    [Fact]
    public void NotDevelopment_NoAccount_FailsLikeBefore()
    {
        var error = Assert.Throws<InvalidOperationException>(() => BlobStorageAuthFactory.Resolve(false, null, null, null, null, _ => null, Now));

        Assert.Equal("AzureBlobAccountName or AzureBlobBaseUrl is required when using managed identity.", error.Message);
    }
    #endregion

    #region Utility
    private static DevelopmentBlobAuthSettings Settings(string thumbprint)
        => new() { TenantId = "00000000-0000-0000-0000-000000000001", ClientId = "00000000-0000-0000-0000-000000000002", CertificateThumbprint = thumbprint };

    private static X509Certificate2 CreateCertificate(DateTimeOffset notBefore, DateTimeOffset notAfter)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=rentall-identity-dev-test", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return request.CreateSelfSigned(notBefore, notAfter);
    }
    #endregion
}
