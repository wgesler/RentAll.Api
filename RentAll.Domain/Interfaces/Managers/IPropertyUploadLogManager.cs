using RentAll.Domain.Models;

namespace RentAll.Domain.Interfaces.Managers;

public interface IPropertyUploadLogManager
{
    Task LogExternalApiAttemptAsync(ExternalPropertyApiAttemptLog attempt, int httpStatusCode, string? responseDetail = null);
    Task LogPropertyCreatedAsync(Guid organizationId, int officeId, Guid vendorId, Guid propertyId, string propertyCode);
    Task LogPropertyUpdatedAsync(Guid organizationId, int officeId, Guid vendorId, Guid propertyId, string propertyCode);
    Task LogPhotoImportQueuedAsync(Guid organizationId, int officeId, Guid vendorId, Guid propertyId, string propertyCode, Guid importId, int photoCount);
    Task LogPhotoUploadedAsync(Guid organizationId, int officeId, Guid vendorId, Guid propertyId, string propertyCode, Guid importId, int photoId, int sortOrder, string url);
    Task LogPhotoFailedAsync(Guid organizationId, int officeId, Guid vendorId, Guid propertyId, string propertyCode, Guid importId, int sortOrder, string url, string errorMessage);
    Task LogExternalSaveFailureAsync(Guid organizationId, int? officeId, Guid? vendorId, string? propertyCode, string eventType, string operation, string errorMessage, int httpStatusCode = 500);
    Task LogPhotoImportFinishedAsync(Guid organizationId, int officeId, Guid vendorId, Guid propertyId, string propertyCode, Guid importId, string status, int completedCount, int failedCount);
}
