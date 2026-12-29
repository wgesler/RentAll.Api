using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using RentAll.Domain.Configuration;
using RentAll.Domain.Enums;
using RentAll.Infrastructure.Services;

namespace RentAll.Test;

/// <summary>
/// Proves dev and staging can never write, overwrite, move or delete production blobs (paths restored from a production database),
/// while their own container still works and production behaves as before.
/// </summary>
public class AzureBlobStorageServiceStorageGuardTests
{
    private const string BaseUrl = "https://rentallstorage.blob.core.windows.net";
    private static readonly Guid OrganizationId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private const string ProdReceiptBlob = "11111111222233334444555555555555/main/receipts/receipt-1.png";
    private static readonly string ProdReceiptPath = $"{BaseUrl}/prod/{ProdReceiptBlob}";

    public static TheoryData<string, string> NonProductionEnvironments => new()
    {
        { "Development", "dev" },
        { "Staging", "stage" }
    };

    #region Non-production: production blobs are untouched
    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public async Task DeleteImage_ProductionPath_DoesNotDeleteProductionBlob(string environment, string container)
    {
        var store = new FakeBlobStore();
        store.Add("prod", ProdReceiptBlob);
        var service = CreateService(store, environment, container);

        var result = await service.DeleteImageAsync(OrganizationId, "Main", ProdReceiptPath, ImageType.Receipts);

        Assert.True(result);
        Assert.True(store.Exists("prod", ProdReceiptBlob));
        Assert.DoesNotContain(store.Changes, change => change.Container == "prod");
    }

    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public async Task DeleteDocument_ProductionPath_DoesNotDeleteProductionBlob(string environment, string container)
    {
        var store = new FakeBlobStore();
        store.Add("prod", ProdReceiptBlob);
        var service = CreateService(store, environment, container);

        await service.DeleteDocumentAsync(OrganizationId, "Main", ProdReceiptPath);

        Assert.True(store.Exists("prod", ProdReceiptBlob));
        Assert.DoesNotContain(store.Changes, change => change.Container == "prod");
    }

    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public async Task DeleteStoredFile_ProductionPath_DoesNotDeleteProductionBlob(string environment, string container)
    {
        var store = new FakeBlobStore();
        store.Add("prod", ProdReceiptBlob);
        var service = CreateService(store, environment, container);

        await service.DeleteStoredFileAsync(ProdReceiptPath);

        Assert.True(store.Exists("prod", ProdReceiptBlob));
        Assert.DoesNotContain(store.Changes, change => change.Container == "prod");
    }

    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public async Task RestoreStoredImage_ProductionPath_DoesNotOverwriteProductionBlob(string environment, string container)
    {
        var store = new FakeBlobStore();
        store.Add("prod", ProdReceiptBlob);
        var service = CreateService(store, environment, container);

        await service.RestoreStoredImageAsync(ProdReceiptPath, [9, 9, 9], "image/png");

        Assert.Equal(FakeBlobStore.OriginalBytes, store.Read("prod", ProdReceiptBlob));
        Assert.DoesNotContain(store.Changes, change => change.Container == "prod");
    }

    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public async Task RelocateStoredImage_ProductionPath_CopiesIntoOwnContainerAndLeavesProductionBlob(string environment, string container)
    {
        var store = new FakeBlobStore();
        store.Add("prod", ProdReceiptBlob);
        var service = CreateService(store, environment, container);

        var moved = await service.RelocateStoredImageAsync(ProdReceiptPath, OrganizationId, "Main", "receipts", "RC-0001", 2048);

        Assert.StartsWith($"{BaseUrl}/{container}/", moved.NewPath);
        Assert.True(store.Exists("prod", ProdReceiptBlob));
        Assert.DoesNotContain(store.Changes, change => change.Container == "prod");
        Assert.Contains(store.Changes, change => change.Container == container && change.Kind == "Upload");
    }

    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public async Task CopyToCorrectOfficeFolder_ProductionPath_CopiesIntoOwnContainer(string environment, string container)
    {
        const string hyphenBlob = "11111111222233334444555555555555/Main Office/receipts/receipt-1.png";
        var store = new FakeBlobStore();
        store.Add("prod", hyphenBlob);
        var service = CreateService(store, environment, container);

        var copied = await service.CopyToCorrectOfficeFolderAsync($"{BaseUrl}/prod/{hyphenBlob}", 2048);

        Assert.False(copied.AlreadyCorrect);
        Assert.StartsWith($"{BaseUrl}/{container}/", copied.NewPath);
        Assert.DoesNotContain(store.Changes, change => change.Container == "prod");
    }

    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public async Task SaveDocument_UploadsToOwnContainerOnly(string environment, string container)
    {
        var store = new FakeBlobStore();
        var service = CreateService(store, environment, container);

        var path = await service.SaveDocumentAsync(OrganizationId, "Main", new MemoryStream([1, 2, 3]), "lease.pdf", "application/pdf", DocumentType.Agreements);

        Assert.StartsWith($"{BaseUrl}/{container}/", path);
        var upload = Assert.Single(store.Changes, change => change.Kind == "Upload");
        Assert.Equal(container, upload.Container);
    }

    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public async Task OtherEnvironmentContainer_IsAlsoProtected(string environment, string container)
    {
        var other = container == "dev" ? "stage" : "dev";
        var store = new FakeBlobStore();
        store.Add(other, ProdReceiptBlob);
        var service = CreateService(store, environment, container);

        await service.DeleteStoredFileAsync($"{BaseUrl}/{other}/{ProdReceiptBlob}");

        Assert.True(store.Exists(other, ProdReceiptBlob));
        Assert.DoesNotContain(store.Changes, change => change.Container == other);
    }
    #endregion

    #region Own container still works
    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public async Task DeleteImage_OwnContainerPath_DeletesBlob(string environment, string container)
    {
        var store = new FakeBlobStore();
        store.Add(container, ProdReceiptBlob);
        var service = CreateService(store, environment, container);

        var result = await service.DeleteImageAsync(OrganizationId, "Main", $"{BaseUrl}/{container}/{ProdReceiptBlob}", ImageType.Receipts);

        Assert.True(result);
        Assert.False(store.Exists(container, ProdReceiptBlob));
    }
    #endregion

    #region Production: unchanged
    [Fact]
    public async Task Production_DeleteImage_ProductionPath_DeletesBlob()
    {
        var store = new FakeBlobStore();
        store.Add("prod", ProdReceiptBlob);
        var service = CreateService(store, "Production", "prod");

        var result = await service.DeleteImageAsync(OrganizationId, "Main", ProdReceiptPath, ImageType.Receipts);

        Assert.True(result);
        Assert.False(store.Exists("prod", ProdReceiptBlob));
    }

    [Fact]
    public async Task Production_RelocateStoredImage_MovesWithinProduction()
    {
        var store = new FakeBlobStore();
        store.Add("prod", ProdReceiptBlob);
        var service = CreateService(store, "Production", "prod");

        var moved = await service.RelocateStoredImageAsync(ProdReceiptPath, OrganizationId, "Main", "receipts", "RC-0001", 2048);

        var newPath = Assert.IsType<string>(moved.NewPath);
        Assert.StartsWith($"{BaseUrl}/prod/", newPath);
        Assert.False(store.Exists("prod", ProdReceiptBlob));
        Assert.True(store.Exists("prod", newPath[($"{BaseUrl}/prod/".Length)..]));
    }

    [Fact]
    public async Task Production_SaveDocument_UploadsToProd()
    {
        var store = new FakeBlobStore();
        var service = CreateService(store, "Production", "prod");

        var path = await service.SaveDocumentAsync(OrganizationId, "Main", new MemoryStream([1, 2, 3]), "lease.pdf", "application/pdf", DocumentType.Agreements);

        Assert.StartsWith($"{BaseUrl}/prod/", path);
    }
    #endregion

    #region Public logos
    private const string OfficeName = "Main";
    private static string ProdLogoBlob => $"{OrganizationId}/main/logo.png";
    private static string EnvLogoBlob(string prefix) => $"{prefix}/{OrganizationId}/main/logo.png";
    private static string ProdLogoUrl => $"{BaseUrl}/public/{OrganizationId}/main/logo.png";

    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public async Task PublicLogo_Save_WritesOwnPrefixOnly(string environment, string container)
    {
        var store = new FakeBlobStore();
        store.Add("public", ProdLogoBlob);
        var service = CreateService(store, environment, container);

        var url = await service.SavePublicOfficeLogoAsync(OrganizationId, OfficeName, new MemoryStream([7, 7]), "image/png");

        Assert.Equal($"{BaseUrl}/public/{EnvLogoBlob(container)}", url);
        Assert.Equal([7, 7], store.Read("public", EnvLogoBlob(container)));
        Assert.Equal(FakeBlobStore.OriginalBytes, store.Read("public", ProdLogoBlob));
        var change = Assert.Single(store.Changes);
        Assert.Equal(("public", EnvLogoBlob(container), "Upload"), (change.Container, change.Blob, change.Kind));
    }

    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public async Task PublicLogo_Replace_OverwritesOwnPrefixOnly(string environment, string container)
    {
        var store = new FakeBlobStore();
        store.Add("public", ProdLogoBlob);
        var service = CreateService(store, environment, container);

        await service.SavePublicOfficeLogoAsync(OrganizationId, OfficeName, new MemoryStream([1]), "image/png");
        await service.SavePublicOfficeLogoAsync(OrganizationId, OfficeName, new MemoryStream([2]), "image/png");

        Assert.Equal([2], store.Read("public", EnvLogoBlob(container)));
        Assert.Equal(FakeBlobStore.OriginalBytes, store.Read("public", ProdLogoBlob));
        Assert.All(store.Changes, change => Assert.Equal(EnvLogoBlob(container), change.Blob));
    }

    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public async Task PublicLogo_Delete_DeletesOwnPrefixOnly(string environment, string container)
    {
        var other = container == "dev" ? "stage" : "dev";
        var store = new FakeBlobStore();
        store.Add("public", ProdLogoBlob);
        store.Add("public", EnvLogoBlob(container));
        store.Add("public", EnvLogoBlob(other));
        var service = CreateService(store, environment, container);

        await service.DeletePublicOfficeLogoAsync(OrganizationId, OfficeName);

        Assert.False(store.Exists("public", EnvLogoBlob(container)));
        Assert.True(store.Exists("public", ProdLogoBlob));
        Assert.True(store.Exists("public", EnvLogoBlob(other)));
        Assert.All(store.Changes, change => Assert.Equal(EnvLogoBlob(container), change.Blob));
    }

    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public async Task PublicLogo_DeleteProductionReferencedPrivateLogo_LeavesProductionBlobs(string environment, string container)
    {
        // Office delete / logo removal in dev or staging: the restored private logo and the production public logo both stay.
        var store = new FakeBlobStore();
        store.Add("prod", ProdReceiptBlob);
        store.Add("public", ProdLogoBlob);
        var service = CreateService(store, environment, container);

        var deleted = await service.DeleteImageAsync(OrganizationId, OfficeName, ProdReceiptPath, ImageType.Logos);
        await service.DeletePublicOfficeLogoAsync(OrganizationId, OfficeName);

        Assert.True(deleted);
        Assert.True(store.Exists("prod", ProdReceiptBlob));
        Assert.True(store.Exists("public", ProdLogoBlob));
        Assert.DoesNotContain(store.Changes, change => change.Container == "prod" || change.Blob == ProdLogoBlob);
    }

    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public async Task PublicContainerPath_PrivateDelete_IsBlocked(string environment, string container)
    {
        var store = new FakeBlobStore();
        store.Add("public", ProdLogoBlob);
        var service = CreateService(store, environment, container);

        await service.DeleteStoredFileAsync(ProdLogoUrl);
        await service.RestoreStoredImageAsync(ProdLogoUrl, [9], "image/png");

        Assert.Equal(FakeBlobStore.OriginalBytes, store.Read("public", ProdLogoBlob));
        Assert.Empty(store.Changes);
    }

    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public void PublicLogoUrl_RestoredProductionLogo_ShowsProductionLogoWithoutCopying(string environment, string container)
    {
        var store = new FakeBlobStore();
        var service = CreateService(store, environment, container);

        var url = service.GetPublicOfficeLogoUrl(OrganizationId, OfficeName, $"{BaseUrl}/prod/{OrganizationId:N}/main/logos/logo-1.png");

        Assert.Equal(ProdLogoUrl, url);
        Assert.Empty(store.Changes);
    }

    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public void PublicLogoUrl_LogoSavedHere_ShowsOwnLogo(string environment, string container)
    {
        var service = CreateService(new FakeBlobStore(), environment, container);

        var url = service.GetPublicOfficeLogoUrl(OrganizationId, OfficeName, $"{BaseUrl}/{container}/{OrganizationId:N}/main/logos/logo-2.png");

        Assert.Equal($"{BaseUrl}/public/{EnvLogoBlob(container)}", url);
    }

    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public void PublicLogoUrl_LogoDeletedHere_DoesNotFallBackToProduction(string environment, string container)
    {
        var service = CreateService(new FakeBlobStore(), environment, container);

        Assert.Equal($"{BaseUrl}/public/{EnvLogoBlob(container)}", service.GetPublicOfficeLogoUrl(OrganizationId, OfficeName, null));
        Assert.Equal($"{BaseUrl}/public/{EnvLogoBlob(container)}", service.GetPublicOfficeLogoUrl(OrganizationId, OfficeName, ""));
    }

    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public void PublicLogoUrl_OfficeNameWithSpaces_IsEscaped(string environment, string container)
    {
        var service = CreateService(new FakeBlobStore(), environment, container);

        var url = service.GetPublicOfficeLogoUrl(OrganizationId, "Main Office", null);

        Assert.Equal($"{BaseUrl}/public/{container}/{OrganizationId}/main%20office/logo.png", url);
    }

    [Fact]
    public async Task Production_PublicLogo_SaveDeleteAndUrl_Unchanged()
    {
        var store = new FakeBlobStore();
        var service = CreateService(store, "Production", "prod");

        var saved = await service.SavePublicOfficeLogoAsync(OrganizationId, OfficeName, new MemoryStream([5]), "image/png");
        Assert.Equal(ProdLogoUrl, saved);
        Assert.Equal([5], store.Read("public", ProdLogoBlob));

        Assert.Equal(ProdLogoUrl, service.GetPublicOfficeLogoUrl(OrganizationId, OfficeName, $"{BaseUrl}/prod/{OrganizationId:N}/main/logos/logo-1.png"));
        Assert.Equal(ProdLogoUrl, service.GetPublicOfficeLogoUrl(OrganizationId, OfficeName, null));
        Assert.Equal(StoragePathBuilder.PublicOfficeLogoUrl(BaseUrl, OrganizationId, "Main Office"), service.GetPublicOfficeLogoUrl(OrganizationId, "Main Office", null));

        await service.DeletePublicOfficeLogoAsync(OrganizationId, OfficeName);
        Assert.False(store.Exists("public", ProdLogoBlob));
    }
    #endregion

    #region Container creation
    [Theory]
    [MemberData(nameof(NonProductionEnvironments))]
    public async Task NonProduction_NeverCreatesContainers(string environment, string container)
    {
        var store = new FakeBlobStore();
        store.Add("prod", ProdReceiptBlob);
        var service = CreateService(store, environment, container);

        await service.SaveDocumentAsync(OrganizationId, "Main", new MemoryStream([1, 2, 3]), "lease.pdf", "application/pdf", DocumentType.Agreements);
        await service.SavePublicOfficeLogoAsync(OrganizationId, "Main", new MemoryStream([7]), "image/png");
        await service.RelocateStoredImageAsync(ProdReceiptPath, OrganizationId, "Main", "receipts", "RC-0001", 2048);
        await service.CopyToCorrectOfficeFolderAsync($"{BaseUrl}/prod/11111111222233334444555555555555/Main Office/receipts/receipt-1.png", 2048);

        Assert.DoesNotContain(store.Changes, change => change.Kind == "CreateContainer");
        Assert.Equal(3, store.Changes.Count(change => change.Kind == "Upload"));
    }

    [Fact]
    public async Task Production_CreatesMissingContainersAsBefore()
    {
        var store = new FakeBlobStore();
        var service = CreateService(store, "Production", "prod");

        await service.SaveDocumentAsync(OrganizationId, "Main", new MemoryStream([1, 2, 3]), "lease.pdf", "application/pdf", DocumentType.Agreements);
        await service.SavePublicOfficeLogoAsync(OrganizationId, "Main", new MemoryStream([7]), "image/png");

        Assert.Equal(["prod", "public"], store.Changes.Where(change => change.Kind == "CreateContainer").Select(change => change.Container));
    }
    #endregion

    #region Utility
    private static AzureBlobStorageService CreateService(FakeBlobStore store, string environment, string container)
    {
        return new AzureBlobStorageService(
            store.CreateServiceClient(),
            new AppSettings { Environment = environment, Container = container },
            Options.Create(new ImageUploadSettings()),
            Options.Create(new StorageSettings { Provider = "AzureBlob", AzureBlobBaseUrl = BaseUrl }),
            NullLogger<AzureBlobStorageService>.Instance);
    }

    private sealed record BlobChange(string Container, string Blob, string Kind);

    /// <summary>In-memory blob account. Records every upload and delete so tests can prove which containers were changed.</summary>
    private sealed class FakeBlobStore
    {
        public static readonly byte[] OriginalBytes = [1, 2, 3, 4];
        private readonly Dictionary<(string Container, string Blob), (byte[] Bytes, string ContentType)> _blobs = new();
        public List<BlobChange> Changes { get; } = [];

        public void Add(string container, string blob) => _blobs[(container, blob)] = (OriginalBytes, "image/png");
        public bool Exists(string container, string blob) => _blobs.ContainsKey((container, blob));
        public byte[] Read(string container, string blob) => _blobs[(container, blob)].Bytes;

        public BlobServiceClient CreateServiceClient()
        {
            var service = new Mock<BlobServiceClient>();
            service.Setup(s => s.GetBlobContainerClient(It.IsAny<string>())).Returns((string name) => CreateContainerClient(name));
            return service.Object;
        }

        private BlobContainerClient CreateContainerClient(string container)
        {
            var client = new Mock<BlobContainerClient>();
            client.SetupGet(c => c.Name).Returns(container);
            client.Setup(c => c.CreateIfNotExistsAsync(It.IsAny<PublicAccessType>(), It.IsAny<IDictionary<string, string>>(), It.IsAny<BlobContainerEncryptionScopeOptions>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() =>
                {
                    Changes.Add(new BlobChange(container, string.Empty, "CreateContainer"));
                    return Response.FromValue(BlobsModelFactory.BlobContainerInfo(ETag.All, DateTimeOffset.UtcNow), Mock.Of<Response>());
                });
            client.Setup(c => c.GetBlobClient(It.IsAny<string>())).Returns((string blob) => CreateBlobClient(container, blob));
            return client.Object;
        }

        private BlobClient CreateBlobClient(string container, string blob)
        {
            var client = new Mock<BlobClient>();
            client.SetupGet(c => c.BlobContainerName).Returns(container);
            client.SetupGet(c => c.Name).Returns(blob);
            client.SetupGet(c => c.Uri).Returns(new Uri($"{BaseUrl}/{container}/{Uri.EscapeDataString(blob).Replace("%2F", "/")}"));
            client.Setup(c => c.ExistsAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => Response.FromValue(Exists(container, blob), Mock.Of<Response>()));
            client.Setup(c => c.DownloadContentAsync())
                .ReturnsAsync(() =>
                {
                    var (bytes, contentType) = _blobs[(container, blob)];
                    var result = BlobsModelFactory.BlobDownloadResult(BinaryData.FromBytes(bytes), BlobsModelFactory.BlobDownloadDetails(contentType: contentType));
                    return Response.FromValue(result, Mock.Of<Response>());
                });
            client.Setup(c => c.UploadAsync(It.IsAny<Stream>(), It.IsAny<BlobUploadOptions>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Stream stream, BlobUploadOptions options, CancellationToken _) =>
                {
                    using var copy = new MemoryStream();
                    stream.CopyTo(copy);
                    _blobs[(container, blob)] = (copy.ToArray(), options?.HttpHeaders?.ContentType ?? "application/octet-stream");
                    Changes.Add(new BlobChange(container, blob, "Upload"));
                    return Response.FromValue(BlobsModelFactory.BlobContentInfo(ETag.All, DateTimeOffset.UtcNow, null, null, null, null, 0), Mock.Of<Response>());
                });
            client.Setup(c => c.DeleteIfExistsAsync(It.IsAny<DeleteSnapshotsOption>(), It.IsAny<BlobRequestConditions>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() =>
                {
                    var existed = _blobs.Remove((container, blob));
                    Changes.Add(new BlobChange(container, blob, "Delete"));
                    return Response.FromValue(existed, Mock.Of<Response>());
                });
            return client.Object;
        }
    }
    #endregion
}
