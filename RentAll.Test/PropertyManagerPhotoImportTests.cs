using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Properties;

namespace RentAll.Test;

/// <summary>
/// PropertyManager external photos: syncing what the partner sent (remove, reorder, queue) and the background download with retries.
/// </summary>
public class PropertyManagerPhotoImportTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid PropertyId = Guid.NewGuid();
    private static readonly Guid VendorId = Guid.NewGuid();
    private static readonly Guid ImportId = Guid.NewGuid();
    private const int OfficeId = 9;
    private const string ListingScope = "Denver/listings/P1";

    private readonly Mock<IPropertyRepository> _propertyRepository = new();
    private readonly Mock<IFileUrlImporter> _fileUrlImporter = new();
    private readonly Mock<IFileService> _fileService = new();
    private readonly Mock<IPropertyUploadLogManager> _propertyUploadLogManager = new();

    #region Sync

    [Fact]
    public async Task Sync_RemovesReordersSkipsAndQueues()
    {
        _propertyRepository.Setup(r => r.GetPropertyPhotosByPropertyIdAsync(PropertyId)).ReturnsAsync(new List<PropertyPhoto>
        {
            new() { PhotoId = 1, PropertyId = PropertyId, Order = 0, PhotoPath = "org/Denver/listings/P1/1.jpg" },
            new() { PhotoId = 2, PropertyId = PropertyId, Order = 1, PhotoPath = "org/Denver/listings/P1/2.jpg" }
        });
        _propertyRepository.Setup(r => r.GetPropertyPhotoImportItemsByPropertyIdAsync(PropertyId)).ReturnsAsync(new List<PropertyPhotoImportItem>
        {
            new() { ImportItemId = 1, Url = "https://a", Status = PropertyPhotoImportItemStatus.Completed, PhotoId = 1 },
            new() { ImportItemId = 2, Url = "https://b", Status = PropertyPhotoImportItemStatus.Completed, PhotoId = 2 },
            new() { ImportItemId = 3, Url = "https://c", Status = PropertyPhotoImportItemStatus.Pending },
            new() { ImportItemId = 4, Url = "https://f", Status = PropertyPhotoImportItemStatus.Failed, AttemptCount = PropertyManager.MaxPhotoImportAttempts },
            new() { ImportItemId = 5, Url = "https://gone", Status = PropertyPhotoImportItemStatus.InProgress }
        });
        IReadOnlyList<PropertyPhotoImportItem>? queuedItems = null;
        _propertyRepository.Setup(r => r.CreatePropertyPhotoImportAsync(It.IsAny<PropertyPhotoImport>(), It.IsAny<IReadOnlyList<PropertyPhotoImportItem>>())).Callback((PropertyPhotoImport import, IReadOnlyList<PropertyPhotoImportItem> items) => queuedItems = items).ReturnsAsync((PropertyPhotoImport import, IReadOnlyList<PropertyPhotoImportItem> items) => import);
        var desired = new List<ExternalPhoto>
        {
            new() { Url = "https://a", SortOrder = 1 },
            new() { Url = " https://c ", SortOrder = 2 },
            new() { Url = "https://f", SortOrder = 3 },
            new() { Url = " https://new ", SortOrder = 4 }
        };

        var (photoImport, error, detail) = await CreateManager().SyncExternalPhotosAsync(Keys(), NewProperty(), desired);

        Assert.Null(error);
        Assert.NotNull(photoImport);
        Assert.Equal(1, photoImport!.PhotoCount);
        Assert.StartsWith("Photos synchronized: 1 removed, 1 reordered, 1 queued", detail);
        _propertyRepository.Verify(r => r.CompletePropertyPhotoImportItemAsync(5, PropertyPhotoImportItemStatus.Failed, null, "Photo was removed from the property"), Times.Once);
        _propertyRepository.Verify(r => r.CompletePropertyPhotoImportItemAsync(3, It.IsAny<PropertyPhotoImportItemStatus>(), It.IsAny<int?>(), It.IsAny<string?>()), Times.Never);
        _fileService.Verify(f => f.DeleteImageAsync(OrganizationId, ListingScope, "org/Denver/listings/P1/2.jpg", ImageType.Photos), Times.Once);
        _propertyRepository.Verify(r => r.DeletePropertyPhotoByIdAsync(2), Times.Once);
        _propertyRepository.Verify(r => r.DeletePropertyPhotoByIdAsync(1), Times.Never);
        _propertyRepository.Verify(r => r.UpdatePropertyPhotoOrderAsync(1, 1), Times.Once);
        var queued = Assert.Single(queuedItems!);
        Assert.Equal("https://new", queued.Url);
        Assert.Equal(4, queued.SortOrder);
        _propertyUploadLogManager.Verify(m => m.LogPhotoImportQueuedAsync(OrganizationId, OfficeId, VendorId, PropertyId, "P1", photoImport.ImportId, 1), Times.Once);
    }

    [Fact]
    public async Task Sync_NothingToChange()
    {
        _propertyRepository.Setup(r => r.GetPropertyPhotosByPropertyIdAsync(PropertyId)).ReturnsAsync(new List<PropertyPhoto> { new() { PhotoId = 1, Order = 0 } });
        _propertyRepository.Setup(r => r.GetPropertyPhotoImportItemsByPropertyIdAsync(PropertyId)).ReturnsAsync(new List<PropertyPhotoImportItem> { new() { ImportItemId = 1, Url = "https://a", Status = PropertyPhotoImportItemStatus.Completed, PhotoId = 1 } });

        var (photoImport, error, detail) = await CreateManager().SyncExternalPhotosAsync(Keys(), NewProperty(), new List<ExternalPhoto> { new() { Url = "https://a", SortOrder = 0 } });

        Assert.Null(photoImport);
        Assert.Null(error);
        Assert.Equal("Photos synchronized.", detail);
        _propertyRepository.Verify(r => r.CreatePropertyPhotoImportAsync(It.IsAny<PropertyPhotoImport>(), It.IsAny<IReadOnlyList<PropertyPhotoImportItem>>()), Times.Never);
    }

    [Fact]
    public async Task Sync_ErrorIsReported()
    {
        _propertyRepository.Setup(r => r.GetPropertyPhotosByPropertyIdAsync(PropertyId)).ThrowsAsync(new Exception("db"));

        var (photoImport, error, _) = await CreateManager().SyncExternalPhotosAsync(Keys(), NewProperty(), new List<ExternalPhoto>());

        Assert.Null(photoImport);
        Assert.Equal("An error occurred while synchronizing property photos", error);
    }

    #endregion

    #region Process Next

    [Fact]
    public async Task ProcessNext_NothingQueued()
    {
        Assert.False(await CreateManager().ProcessNextPhotoImportAsync(CancellationToken.None));
    }

    [Fact]
    public async Task ProcessNext_SavesPhotoAndFinishesImport()
    {
        SetupClaim(attemptCount: 1);
        _fileUrlImporter.Setup(f => f.DownloadAndSavePhotoAsync(OrganizationId, ListingScope, "https://a")).ReturnsAsync(((string?)"org/p.jpg", (string?)null));
        _propertyRepository.Setup(r => r.CreatePropertyPhotoAsync(It.IsAny<PropertyPhoto>())).ReturnsAsync((PropertyPhoto p) => { p.PhotoId = 77; return p; });
        SetupImportItems(PropertyPhotoImportItemStatus.Completed);

        Assert.True(await CreateManager().ProcessNextPhotoImportAsync(CancellationToken.None));

        _propertyRepository.Verify(r => r.CreatePropertyPhotoAsync(It.Is<PropertyPhoto>(p => p.PropertyId == PropertyId && p.Order == 2 && p.PhotoPath == "org/p.jpg")), Times.Once);
        _propertyRepository.Verify(r => r.CompletePropertyPhotoImportItemAsync(5, PropertyPhotoImportItemStatus.Completed, 77, null), Times.Once);
        _propertyUploadLogManager.Verify(m => m.LogPhotoUploadedAsync(OrganizationId, OfficeId, VendorId, PropertyId, "P1", ImportId, 77, 2, "https://a"), Times.Once);
        _propertyUploadLogManager.Verify(m => m.LogPhotoImportFinishedAsync(OrganizationId, OfficeId, VendorId, PropertyId, "P1", ImportId, "Success", 1, 0), Times.Once);
    }

    [Fact]
    public async Task ProcessNext_FailedDownloadIsRetried()
    {
        SetupClaim(attemptCount: 1);
        _fileUrlImporter.Setup(f => f.DownloadAndSavePhotoAsync(OrganizationId, ListingScope, "https://a")).ReturnsAsync(((string?)null, (string?)"404"));

        await CreateManager().ProcessNextPhotoImportAsync(CancellationToken.None);

        _propertyRepository.Verify(r => r.RetryPropertyPhotoImportItemAsync(5, "404", 5), Times.Once);
        _propertyRepository.Verify(r => r.CompletePropertyPhotoImportItemAsync(It.IsAny<int>(), It.IsAny<PropertyPhotoImportItemStatus>(), It.IsAny<int?>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task ProcessNext_LastAttemptFailsForGood()
    {
        SetupClaim(attemptCount: PropertyManager.MaxPhotoImportAttempts);
        _fileUrlImporter.Setup(f => f.DownloadAndSavePhotoAsync(OrganizationId, ListingScope, "https://a")).ReturnsAsync(((string?)null, (string?)"404"));
        SetupImportItems(PropertyPhotoImportItemStatus.Failed);

        await CreateManager().ProcessNextPhotoImportAsync(CancellationToken.None);

        const string finalMessage = "404 (failed after 3 attempts)";
        _propertyRepository.Verify(r => r.RetryPropertyPhotoImportItemAsync(It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<int>()), Times.Never);
        _propertyRepository.Verify(r => r.CompletePropertyPhotoImportItemAsync(5, PropertyPhotoImportItemStatus.Failed, null, finalMessage), Times.Once);
        _propertyUploadLogManager.Verify(m => m.LogPhotoFailedAsync(OrganizationId, OfficeId, VendorId, PropertyId, "P1", ImportId, 2, "https://a", finalMessage), Times.Once);
        _propertyUploadLogManager.Verify(m => m.LogPhotoImportFinishedAsync(OrganizationId, OfficeId, VendorId, PropertyId, "P1", ImportId, "Failed", 0, 1), Times.Once);
    }

    [Fact]
    public async Task ProcessNext_MixedResultsArePartial()
    {
        SetupClaim(attemptCount: 1);
        _fileUrlImporter.Setup(f => f.DownloadAndSavePhotoAsync(OrganizationId, ListingScope, "https://a")).ReturnsAsync(((string?)"org/p.jpg", (string?)null));
        _propertyRepository.Setup(r => r.CreatePropertyPhotoAsync(It.IsAny<PropertyPhoto>())).ReturnsAsync((PropertyPhoto p) => { p.PhotoId = 77; return p; });
        SetupImportItems(PropertyPhotoImportItemStatus.Completed, PropertyPhotoImportItemStatus.Failed);

        await CreateManager().ProcessNextPhotoImportAsync(CancellationToken.None);

        _propertyUploadLogManager.Verify(m => m.LogPhotoImportFinishedAsync(OrganizationId, OfficeId, VendorId, PropertyId, "P1", ImportId, "Partial", 1, 1), Times.Once);
    }

    [Fact]
    public async Task ProcessNext_StillPendingItemsDoNotFinishImport()
    {
        SetupClaim(attemptCount: 1);
        _fileUrlImporter.Setup(f => f.DownloadAndSavePhotoAsync(OrganizationId, ListingScope, "https://a")).ReturnsAsync(((string?)"org/p.jpg", (string?)null));
        _propertyRepository.Setup(r => r.CreatePropertyPhotoAsync(It.IsAny<PropertyPhoto>())).ReturnsAsync((PropertyPhoto p) => { p.PhotoId = 77; return p; });
        SetupImportItems(PropertyPhotoImportItemStatus.Completed, PropertyPhotoImportItemStatus.Pending);

        await CreateManager().ProcessNextPhotoImportAsync(CancellationToken.None);

        _propertyUploadLogManager.Verify(m => m.LogPhotoImportFinishedAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task ProcessNext_UnexpectedErrorCountsAsFailedAttempt()
    {
        SetupClaim(attemptCount: 1);
        _fileUrlImporter.Setup(f => f.DownloadAndSavePhotoAsync(OrganizationId, ListingScope, "https://a")).ThrowsAsync(new Exception("socket"));

        Assert.True(await CreateManager().ProcessNextPhotoImportAsync(CancellationToken.None));

        _propertyRepository.Verify(r => r.RetryPropertyPhotoImportItemAsync(5, "Unable to add photo", 5), Times.Once);
    }

    #endregion

    #region Private Helpers

    private static ExternalPhotoKeys Keys() => new() { OrganizationId = OrganizationId, OfficeId = OfficeId, VendorId = VendorId, PropertyCode = "P1" };

    private static Property NewProperty() => new() { PropertyId = PropertyId, OrganizationId = OrganizationId, OfficeId = OfficeId, OfficeName = "Denver", PropertyCode = "P1" };

    private void SetupClaim(int attemptCount)
    {
        _propertyRepository.Setup(r => r.ClaimNextPropertyPhotoImportItemAsync()).ReturnsAsync(new PropertyPhotoImportClaim
        {
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            VendorId = VendorId,
            PropertyId = PropertyId,
            PropertyCode = "P1",
            OfficeName = "Denver",
            Item = new PropertyPhotoImportItem { ImportItemId = 5, ImportId = ImportId, Url = "https://a", SortOrder = 2, AttemptCount = attemptCount }
        });
    }

    private void SetupImportItems(params PropertyPhotoImportItemStatus[] statuses)
    {
        _propertyRepository.Setup(r => r.GetPropertyPhotoImportItemsByImportIdAsync(ImportId)).ReturnsAsync(statuses.Select((status, index) => new PropertyPhotoImportItem { ImportItemId = index + 1, ImportId = ImportId, Status = status }).ToList());
    }

    private PropertyManager CreateManager()
    {
        return new PropertyManager(_propertyRepository.Object, null!, null!, _fileUrlImporter.Object, _fileService.Object, _propertyUploadLogManager.Object, null!, null!, NullLogger<PropertyManager>.Instance);
    }

    #endregion
}
