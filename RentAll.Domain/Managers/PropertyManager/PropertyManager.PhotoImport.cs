using Microsoft.Extensions.Logging;
using RentAll.Domain.Constants;
using RentAll.Domain.Enums;
using RentAll.Domain.Helpers;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Properties;

namespace RentAll.Domain.Managers;

public partial class PropertyManager
{
    #region External Photos
    // Photos a partner sends with a property. Sync decides what changes (remove, reorder, queue new URLs); the background
    // worker then calls ProcessNextPhotoImportAsync to download queued photos one at a time.
    public const int MaxPhotoImportAttempts = 3;
    private const int RetryDelayMinutes = 5;

    public async Task<(PropertyPhotoImportQueued? PhotoImport, string? ErrorMessage, string? Detail)> SyncExternalPhotosAsync(
        ExternalPhotoKeys keys,
        Property property,
        IReadOnlyList<ExternalPhoto> desiredPhotos)
    {
        try
        {
            var listingScope = ListingPhotoScope.Build(property.OfficeName, property.PropertyCode);
            var desiredByUrl = desiredPhotos
                .GroupBy(photo => NormalizePhotoUrl(photo.Url))
                .ToDictionary(group => group.Key, group => group.Last());

            var existingPhotos = (await _propertyRepository.GetPropertyPhotosByPropertyIdAsync(property.PropertyId)).ToList();
            var importItems = await GetPropertyPhotoImportHistoryAsync(property.PropertyId);

            var urlToPhotoId = BuildUrlToPhotoIdMap(importItems);
            var photoIdToUrl = urlToPhotoId
                .GroupBy(pair => pair.Value)
                .ToDictionary(group => group.Key, group => group.First().Key);
            var pendingOrInProgressUrls = importItems
                .Where(item => item.Status is PropertyPhotoImportItemStatus.Pending or PropertyPhotoImportItemStatus.InProgress)
                .Select(item => NormalizePhotoUrl(item.Url))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            // Photos that already failed every attempt are final: never queued again for this property.
            var finalFailedUrls = importItems
                .Where(item => item.Status == PropertyPhotoImportItemStatus.Failed && item.AttemptCount >= MaxPhotoImportAttempts)
                .Select(item => NormalizePhotoUrl(item.Url))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var importItem in importItems)
            {
                if (importItem.Status is not PropertyPhotoImportItemStatus.Pending and not PropertyPhotoImportItemStatus.InProgress)
                    continue;

                if (desiredByUrl.ContainsKey(NormalizePhotoUrl(importItem.Url)))
                    continue;

                await _propertyRepository.CompletePropertyPhotoImportItemAsync(
                    importItem.ImportItemId,
                    PropertyPhotoImportItemStatus.Failed,
                    null,
                    "Photo was removed from the property");
            }

            var removedCount = 0;
            foreach (var existingPhoto in existingPhotos)
            {
                if (!photoIdToUrl.TryGetValue(existingPhoto.PhotoId, out var existingUrl)
                    || !desiredByUrl.ContainsKey(existingUrl))
                {
                    await DeletePropertyPhotoAsync(property.OrganizationId, listingScope, existingPhoto);
                    removedCount++;
                }
            }

            var reorderedCount = 0;
            var photosToQueue = new List<ExternalPhoto>();
            foreach (var desiredPhoto in desiredPhotos)
            {
                var normalizedUrl = NormalizePhotoUrl(desiredPhoto.Url);
                if (urlToPhotoId.TryGetValue(normalizedUrl, out var photoId))
                {
                    var existingPhoto = existingPhotos.FirstOrDefault(photo => photo.PhotoId == photoId);
                    if (existingPhoto != null && existingPhoto.Order != desiredPhoto.SortOrder)
                    {
                        await _propertyRepository.UpdatePropertyPhotoOrderAsync(photoId, desiredPhoto.SortOrder);
                        reorderedCount++;
                    }

                    continue;
                }

                if (pendingOrInProgressUrls.Contains(normalizedUrl) || finalFailedUrls.Contains(normalizedUrl))
                    continue;

                photosToQueue.Add(desiredPhoto);
            }

            PropertyPhotoImportQueued? photoImport = null;
            if (photosToQueue.Count > 0)
            {
                var (queuedImport, queueError) = await QueuePhotoImportInternalAsync(keys, property.PropertyId, photosToQueue);
                if (queueError != null)
                    return (null, queueError, null);

                photoImport = queuedImport;
            }

            var detail = BuildSyncDetail(removedCount, reorderedCount, photoImport);
            return (photoImport, null, detail);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error synchronizing external property photos. OrganizationId={OrganizationId}, OfficeId={OfficeId}, PropertyCode={PropertyCode}, VendorId={VendorId}, PhotoCount={PhotoCount}",
                keys.OrganizationId,
                keys.OfficeId,
                keys.PropertyCode,
                keys.VendorId,
                desiredPhotos.Count);
            return (null, "An error occurred while synchronizing property photos", null);
        }
    }

    private async Task<(PropertyPhotoImportQueued? PhotoImport, string? ErrorMessage)> QueuePhotoImportInternalAsync(
        ExternalPhotoKeys keys,
        Guid propertyId,
        IReadOnlyList<ExternalPhoto> photos)
    {
        try
        {
            var importId = Guid.NewGuid();
            var import = new PropertyPhotoImport
            {
                ImportId = importId,
                OrganizationId = keys.OrganizationId,
                OfficeId = keys.OfficeId,
                VendorId = keys.VendorId,
                PropertyId = propertyId,
                PropertyCode = keys.PropertyCode,
                Status = PropertyPhotoImportStatus.Pending
            };

            var items = photos
                .Select((photo, index) => new PropertyPhotoImportItem
                {
                    ImportId = importId,
                    ItemIndex = index,
                    Url = photo.Url.Trim(),
                    SortOrder = photo.SortOrder,
                    Status = PropertyPhotoImportItemStatus.Pending
                })
                .ToList();

            await _propertyRepository.CreatePropertyPhotoImportAsync(import, items);

            await _propertyUploadLogManager.LogPhotoImportQueuedAsync(
                keys.OrganizationId,
                keys.OfficeId,
                keys.VendorId,
                propertyId,
                keys.PropertyCode,
                importId,
                items.Count);

            return (new PropertyPhotoImportQueued
            {
                ImportId = importId,
                PropertyCode = keys.PropertyCode,
                Status = PropertyPhotoImportStatus.Pending.ToString(),
                PhotoCount = items.Count
            }, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error queueing external property photo import. OrganizationId={OrganizationId}, OfficeId={OfficeId}, PropertyCode={PropertyCode}, VendorId={VendorId}, PhotoCount={PhotoCount}",
                keys.OrganizationId,
                keys.OfficeId,
                keys.PropertyCode,
                keys.VendorId,
                photos.Count);
            return (null, "An error occurred while queueing property photos");
        }
    }

    private async Task<List<PropertyPhotoImportItem>> GetPropertyPhotoImportHistoryAsync(Guid propertyId)
    {
        try
        {
            return (await _propertyRepository.GetPropertyPhotoImportItemsByPropertyIdAsync(propertyId)).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Unable to load property photo import history. PropertyId={PropertyId}",
                propertyId);
            return [];
        }
    }

    private async Task DeletePropertyPhotoAsync(Guid organizationId, string listingScope, PropertyPhoto photo)
    {
        if (!string.IsNullOrWhiteSpace(photo.PhotoPath))
            await _fileService.DeleteImageAsync(organizationId, listingScope, photo.PhotoPath, ImageType.Photos);

        await _propertyRepository.DeletePropertyPhotoByIdAsync(photo.PhotoId);
    }

    private static Dictionary<string, int> BuildUrlToPhotoIdMap(IEnumerable<PropertyPhotoImportItem> importItems)
    {
        var urlToPhotoId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in importItems
                     .Where(item => item.Status == PropertyPhotoImportItemStatus.Completed && item.PhotoId.HasValue)
                     .OrderByDescending(item => item.CompletedOn ?? DateTimeOffset.MinValue))
        {
            var normalizedUrl = NormalizePhotoUrl(item.Url);
            urlToPhotoId.TryAdd(normalizedUrl, item.PhotoId!.Value);
        }

        return urlToPhotoId;
    }

    private static string BuildSyncDetail(int removedCount, int reorderedCount, PropertyPhotoImportQueued? photoImport)
    {
        var parts = new List<string>();
        if (removedCount > 0)
            parts.Add($"{removedCount} removed");

        if (reorderedCount > 0)
            parts.Add($"{reorderedCount} reordered");

        if (photoImport != null)
            parts.Add($"{photoImport.PhotoCount} queued (ImportId={photoImport.ImportId})");

        return parts.Count == 0 ? "Photos synchronized." : $"Photos synchronized: {string.Join(", ", parts)}.";
    }

    private static string NormalizePhotoUrl(string url) => url.Trim();

    public async Task<bool> ProcessNextPhotoImportAsync(CancellationToken cancellationToken)
    {
        var claim = await _propertyRepository.ClaimNextPropertyPhotoImportItemAsync();
        if (claim == null)
            return false;

        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var listingScope = ListingPhotoScope.Build(claim.OfficeName, claim.PropertyCode);
            var (photoPath, downloadError) = await _fileUrlImporter.DownloadAndSavePhotoAsync(claim.OrganizationId, listingScope, claim.Item.Url);
            if (string.IsNullOrWhiteSpace(photoPath))
            {
                await HandleFailedAttemptAsync(claim, downloadError ?? "Unable to save photo file");
                return true;
            }

            var photo = new PropertyPhoto
            {
                PropertyId = claim.PropertyId,
                Order = claim.Item.SortOrder,
                PhotoPath = photoPath
            };

            var created = await _propertyRepository.CreatePropertyPhotoAsync(photo);
            await _propertyRepository.CompletePropertyPhotoImportItemAsync(
                claim.Item.ImportItemId,
                PropertyPhotoImportItemStatus.Completed,
                created.PhotoId,
                null);
            await _propertyUploadLogManager.LogPhotoUploadedAsync(
                claim.OrganizationId,
                claim.OfficeId,
                claim.VendorId,
                claim.PropertyId,
                claim.PropertyCode,
                claim.Item.ImportId,
                created.PhotoId,
                claim.Item.SortOrder,
                claim.Item.Url);
            await TryLogPhotoImportFinishedAsync(claim);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error processing external property photo import item. OrganizationId={OrganizationId}, OfficeId={OfficeId}, ImportItemId={ImportItemId}, ImportId={ImportId}, Attempt={Attempt}, Url={PhotoUrl}",
                claim.OrganizationId,
                claim.OfficeId,
                claim.Item.ImportItemId,
                claim.Item.ImportId,
                claim.Item.AttemptCount,
                claim.Item.Url);

            await HandleFailedAttemptAsync(claim, "Unable to add photo");
        }

        return true;
    }

    /// <summary>
    /// A failed download is tried again after RetryDelayMinutes, up to MaxPhotoImportAttempts in all. The last failure is
    /// final: the item is marked Failed, logged once to Property Uploads, and never queued again for this property.
    /// </summary>
    private async Task HandleFailedAttemptAsync(PropertyPhotoImportClaim claim, string errorMessage)
    {
        if (claim.Item.AttemptCount < MaxPhotoImportAttempts)
        {
            await _propertyRepository.RetryPropertyPhotoImportItemAsync(claim.Item.ImportItemId, errorMessage, RetryDelayMinutes);
            return;
        }

        var finalMessage = $"{errorMessage} (failed after {MaxPhotoImportAttempts} attempts)";
        if (finalMessage.Length > 500)
            finalMessage = finalMessage[..500];

        await _propertyRepository.CompletePropertyPhotoImportItemAsync(claim.Item.ImportItemId, PropertyPhotoImportItemStatus.Failed, null, finalMessage);
        await _propertyUploadLogManager.LogPhotoFailedAsync(claim.OrganizationId, claim.OfficeId, claim.VendorId, claim.PropertyId, claim.PropertyCode, claim.Item.ImportId, claim.Item.SortOrder, claim.Item.Url, finalMessage);
        await TryLogPhotoImportFinishedAsync(claim);
    }

    private async Task TryLogPhotoImportFinishedAsync(PropertyPhotoImportClaim claim)
    {
        var items = (await _propertyRepository.GetPropertyPhotoImportItemsByImportIdAsync(claim.Item.ImportId)).ToList();
        if (items.Any(x => x.Status is PropertyPhotoImportItemStatus.Pending or PropertyPhotoImportItemStatus.InProgress))
            return;

        var completedCount = items.Count(x => x.Status == PropertyPhotoImportItemStatus.Completed);
        var failedCount = items.Count(x => x.Status == PropertyPhotoImportItemStatus.Failed);
        var status = failedCount == 0
            ? PropertyUploadLogStatuses.Success
            : completedCount == 0
                ? PropertyUploadLogStatuses.Failed
                : PropertyUploadLogStatuses.Partial;

        await _propertyUploadLogManager.LogPhotoImportFinishedAsync(
            claim.OrganizationId,
            claim.OfficeId,
            claim.VendorId,
            claim.PropertyId,
            claim.PropertyCode,
            claim.Item.ImportId,
            status,
            completedCount,
            failedCount);
    }
    #endregion
}
