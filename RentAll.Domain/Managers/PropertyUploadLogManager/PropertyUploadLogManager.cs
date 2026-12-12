using RentAll.Domain.Constants;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Models;

namespace RentAll.Domain.Managers;

/// <summary>
/// Writes the PropertyUploadLog rows for the external (API key) endpoints: properties, photos, owners, contacts, reservations, leads and tickets.
/// </summary>
public class PropertyUploadLogManager : IPropertyUploadLogManager
{
    private const int MaxUrlLength = 2048;
    private const int MaxMessageLength = 2500;
    private readonly ILoggingRepository _loggingRepository;

    public PropertyUploadLogManager(ILoggingRepository loggingRepository)
    {
        _loggingRepository = loggingRepository;
    }

    public Task LogExternalApiAttemptAsync(ExternalPropertyApiAttemptLog attempt, int httpStatusCode, string? responseDetail = null)
    {
        if (attempt.OrganizationId == Guid.Empty)
            return Task.CompletedTask;

        var detail = string.IsNullOrWhiteSpace(responseDetail) ? attempt.Detail : responseDetail;
        if (string.IsNullOrWhiteSpace(detail))
            detail = httpStatusCode >= 200 && httpStatusCode < 300 ? "OK" : "Request failed";

        return AddAsync(new PropertyUploadLog
        {
            OrganizationId = attempt.OrganizationId,
            OfficeId = attempt.OfficeId,
            VendorId = attempt.VendorId,
            PropertyId = attempt.PropertyId,
            PropertyCode = attempt.PropertyCode,
            EventType = attempt.EventType,
            Status = ResolveExternalApiAttemptStatus(httpStatusCode),
            ImportId = attempt.ImportId,
            Message = TruncateMessage(BuildExternalApiAttemptMessage(attempt.Operation, httpStatusCode, detail))
        });
    }

    public Task LogPropertyCreatedAsync(Guid organizationId, int officeId, Guid vendorId, Guid propertyId, string propertyCode)
    {
        return LogExternalApiAttemptAsync(new ExternalPropertyApiAttemptLog
        {
            OrganizationId = organizationId,
            OfficeId = officeId,
            VendorId = vendorId,
            PropertyId = propertyId,
            PropertyCode = propertyCode,
            EventType = PropertyUploadLogEvents.PropertyCreate,
            Operation = PropertyUploadLogOperations.CreateProperty,
            Detail = $"Property {propertyCode} created."
        }, 200);
    }

    public Task LogPropertyUpdatedAsync(Guid organizationId, int officeId, Guid vendorId, Guid propertyId, string propertyCode)
    {
        return LogExternalApiAttemptAsync(new ExternalPropertyApiAttemptLog
        {
            OrganizationId = organizationId,
            OfficeId = officeId,
            VendorId = vendorId,
            PropertyId = propertyId,
            PropertyCode = propertyCode,
            EventType = PropertyUploadLogEvents.PropertyUpdate,
            Operation = PropertyUploadLogOperations.UpdateProperty,
            Detail = $"Property {propertyCode} updated."
        }, 200);
    }

    public Task LogPhotoImportQueuedAsync(Guid organizationId, int officeId, Guid vendorId, Guid propertyId, string propertyCode, Guid importId, int photoCount)
    {
        return AddAsync(new PropertyUploadLog
        {
            OrganizationId = organizationId,
            OfficeId = officeId,
            VendorId = vendorId,
            PropertyId = propertyId,
            PropertyCode = propertyCode,
            EventType = PropertyUploadLogEvents.PhotoImport,
            Status = PropertyUploadLogStatuses.Pending,
            ImportId = importId,
            Message = TruncateMessage($"Photo import queued for {propertyCode}: {photoCount} URL(s). ImportId={importId}.")
        });
    }

    public Task LogPhotoUploadedAsync(Guid organizationId, int officeId, Guid vendorId, Guid propertyId, string propertyCode, Guid importId, int photoId, int sortOrder, string url)
    {
        return AddAsync(new PropertyUploadLog
        {
            OrganizationId = organizationId,
            OfficeId = officeId,
            VendorId = vendorId,
            PropertyId = propertyId,
            PropertyCode = propertyCode,
            EventType = PropertyUploadLogEvents.Photo,
            Status = PropertyUploadLogStatuses.Success,
            ImportId = importId,
            PhotoId = photoId,
            Url = TruncateUrl(url),
            Message = TruncateMessage($"Photo uploaded for {propertyCode} (sort order {sortOrder}, photoId {photoId}).")
        });
    }

    public Task LogPhotoFailedAsync(Guid organizationId, int officeId, Guid vendorId, Guid propertyId, string propertyCode, Guid importId, int sortOrder, string url, string errorMessage)
    {
        return AddAsync(new PropertyUploadLog
        {
            OrganizationId = organizationId,
            OfficeId = officeId,
            VendorId = vendorId,
            PropertyId = propertyId,
            PropertyCode = propertyCode,
            EventType = PropertyUploadLogEvents.Photo,
            Status = PropertyUploadLogStatuses.Failed,
            ImportId = importId,
            Url = TruncateUrl(url),
            Message = TruncateMessage($"Photo failed for {propertyCode} (sort order {sortOrder}): {errorMessage}")
        });
    }

    public Task LogExternalSaveFailureAsync(Guid organizationId, int? officeId, Guid? vendorId, string? propertyCode, string eventType, string operation, string errorMessage, int httpStatusCode = 500)
    {
        return LogExternalApiAttemptAsync(new ExternalPropertyApiAttemptLog
        {
            OrganizationId = organizationId,
            OfficeId = officeId,
            VendorId = vendorId,
            PropertyCode = propertyCode,
            EventType = eventType,
            Operation = operation,
            Detail = errorMessage
        }, httpStatusCode, errorMessage);
    }

    public Task LogPhotoImportFinishedAsync(Guid organizationId, int officeId, Guid vendorId, Guid propertyId, string propertyCode, Guid importId, string status, int completedCount, int failedCount)
    {
        return AddAsync(new PropertyUploadLog
        {
            OrganizationId = organizationId,
            OfficeId = officeId,
            VendorId = vendorId,
            PropertyId = propertyId,
            PropertyCode = propertyCode,
            EventType = PropertyUploadLogEvents.PhotoImport,
            Status = status,
            ImportId = importId,
            Message = TruncateMessage($"Photo import finished for {propertyCode}: {completedCount} succeeded, {failedCount} failed. ImportId={importId}.")
        });
    }

    private Task AddAsync(PropertyUploadLog log)
    {
        return _loggingRepository.AddPropertyUploadLogAsync(log);
    }

    private static string TruncateMessage(string message)
    {
        return message.Length <= MaxMessageLength ? message : message[..MaxMessageLength];
    }

    private static string TruncateUrl(string url)
    {
        var trimmed = url.Trim();
        return trimmed.Length <= MaxUrlLength ? trimmed : trimmed[..MaxUrlLength];
    }

    private static string ResolveExternalApiAttemptStatus(int httpStatusCode)
    {
        if (httpStatusCode == 202)
            return PropertyUploadLogStatuses.Pending;

        return httpStatusCode >= 200 && httpStatusCode < 300
            ? PropertyUploadLogStatuses.Success
            : PropertyUploadLogStatuses.Failed;
    }

    private static string BuildExternalApiAttemptMessage(string operation, int httpStatusCode, string detail)
        => $"{operation} returned HTTP {httpStatusCode}: {detail}";
}
