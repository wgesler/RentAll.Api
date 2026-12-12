using RentAll.Domain.Models;
using RentAll.Domain.Models.Common;

namespace RentAll.Domain.Interfaces.Managers;

public interface IDocumentManager
{
    Task<Document> GenerateFromHtmlAsync(Guid organizationId, Guid currentUserId, string htmlContent, bool landscape, string? fileName, int? officeId, Guid? propertyId, Guid? reservationId, int documentTypeId);
    Task<Document> UpsertByNameAsync(Document incoming, FileDetails? fileDetails, Guid currentUserId);
    Task DeleteDocumentAsync(Guid documentId, Guid organizationId);
}
