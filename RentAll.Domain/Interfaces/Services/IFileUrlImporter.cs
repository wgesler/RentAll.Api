using RentAll.Domain.Enums;

namespace RentAll.Domain.Interfaces.Services;

public interface IFileUrlImporter
{
    Task<(string? PhotoPath, string? ErrorMessage)> DownloadAndSavePhotoAsync(Guid organizationId, string listingScope, string url);
    Task<(string? StoredPath, string? ErrorMessage)> DownloadAndSaveDocumentAsync(Guid organizationId, string? officeName, string url, ImageType imageType, bool allowPdf);
    Task<(string? StoredPath, string? ErrorMessage)> DownloadAndSavePropertyAgreementAsync(Guid organizationId, string? officeName, string url);
}
