using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Common;

namespace RentAll.Domain.Managers;

public class DocumentManager : IDocumentManager
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IFileService _fileService;
    private readonly IFileAttachmentHelper _fileAttachmentHelper;
    private readonly IPdfGenerationService _pdfGenerationService;

    public DocumentManager(IDocumentRepository documentRepository, IOrganizationRepository organizationRepository, IFileService fileService, IFileAttachmentHelper fileAttachmentHelper, IPdfGenerationService pdfGenerationService)
    {
        _documentRepository = documentRepository;
        _organizationRepository = organizationRepository;
        _fileService = fileService;
        _fileAttachmentHelper = fileAttachmentHelper;
        _pdfGenerationService = pdfGenerationService;
    }

    #region Generate
    /// <summary>
    /// Turns the HTML into a PDF and saves it as a document. If a document with the same name exists (even deleted), it is replaced and restored.
    /// </summary>
    public async Task<Document> GenerateFromHtmlAsync(Guid organizationId, Guid currentUserId, string htmlContent, bool landscape, string? fileName, int? officeId, Guid? propertyId, Guid? reservationId, int documentTypeId)
    {
        // Generate PDF from HTML
        var pdfBytes = await _pdfGenerationService.ConvertHtmlToPdfAsync(htmlContent, new PdfOptions
        {
            Landscape = landscape
        });
        var pdfBase64 = Convert.ToBase64String(pdfBytes);

        var pdfFileName = fileName ?? $"document-{Guid.NewGuid()}.pdf";
        var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(pdfFileName);
        var pdfFileDetails = new FileDetails { File = pdfBase64, FileName = pdfFileName, ContentType = "application/pdf" };

        // Check if document exists by name
        var existing = await _documentRepository.GetDocumentByNameAsync(fileNameWithoutExtension, organizationId);

        if (existing != null)
        {
            // Update existing document (including deleted ones - restore them)
            var model = new Document
            {
                DocumentId = existing.DocumentId,
                OrganizationId = existing.OrganizationId,
                OfficeId = officeId ?? existing.OfficeId,
                PropertyId = propertyId,
                ReservationId = reservationId,
                DocumentType = (DocumentType)documentTypeId,
                FileName = fileNameWithoutExtension,
                FileExtension = Path.GetExtension(pdfFileName),
                ContentType = "application/pdf",
                DocumentPath = string.Empty, // Will be set when saving file
                IsDeleted = false, // Always set to not deleted
                CreatedOn = existing.CreatedOn,
                CreatedBy = existing.CreatedBy,
                ModifiedBy = currentUserId
            };

            model.DocumentPath = await _fileAttachmentHelper.ResolveDocumentPathForUpdateAsync(existing.OrganizationId, existing.OfficeName, pdfFileDetails, (DocumentType)documentTypeId, existing.DocumentPath, existing.DocumentPath) ?? string.Empty;
            return await _documentRepository.UpdateByIdAsync(model);
        }

        var newModel = new Document
        {
            OrganizationId = organizationId,
            OfficeId = officeId,
            PropertyId = propertyId,
            ReservationId = reservationId,
            DocumentType = (DocumentType)documentTypeId,
            FileName = fileNameWithoutExtension,
            FileExtension = Path.GetExtension(pdfFileName),
            ContentType = "application/pdf",
            DocumentPath = string.Empty,
            IsDeleted = false,
            CreatedBy = currentUserId
        };

        newModel.DocumentPath = await _fileAttachmentHelper.SaveDocumentIfPresentAsync(organizationId, await GetOfficeNameAsync(officeId, organizationId), pdfFileDetails, (DocumentType)documentTypeId) ?? string.Empty;
        return await _documentRepository.CreateAsync(newModel);
    }
    #endregion

    #region Upsert
    /// <summary>
    /// Creates the document, or replaces the one with the same name (restoring it if deleted).
    /// On replace, office/property/reservation keep their existing values when not supplied.
    /// </summary>
    public async Task<Document> UpsertByNameAsync(Document incoming, FileDetails? fileDetails, Guid currentUserId)
    {
        // Check if document exists by name
        var existing = await _documentRepository.GetDocumentByNameAsync(incoming.FileName, incoming.OrganizationId);

        if (existing != null)
        {
            // Update existing document (including deleted ones - restore them)
            var model = new Document
            {
                DocumentId = existing.DocumentId,
                OrganizationId = existing.OrganizationId,
                OfficeId = incoming.OfficeId ?? existing.OfficeId,
                PropertyId = incoming.PropertyId ?? existing.PropertyId,
                ReservationId = incoming.ReservationId ?? existing.ReservationId,
                DocumentType = incoming.DocumentType,
                FileName = incoming.FileName,
                FileExtension = incoming.FileExtension,
                ContentType = incoming.ContentType,
                DocumentPath = string.Empty, // Will be set when saving file
                IsDeleted = false,
                CreatedOn = existing.CreatedOn,
                CreatedBy = existing.CreatedBy,
                ModifiedBy = currentUserId
            };
            model.DocumentPath = await _fileAttachmentHelper.ResolveDocumentPathForUpdateAsync(existing.OrganizationId, existing.OfficeName, fileDetails, incoming.DocumentType, existing.DocumentPath, null) ?? string.Empty;

            return await _documentRepository.UpdateByIdAsync(model);
        }

        incoming.DocumentPath = await _fileAttachmentHelper.SaveDocumentIfPresentAsync(incoming.OrganizationId, await GetOfficeNameAsync(incoming.OfficeId, incoming.OrganizationId), fileDetails, incoming.DocumentType) ?? string.Empty;
        return await _documentRepository.CreateAsync(incoming);
    }
    #endregion

    #region Delete
    /// <summary>
    /// Deletes the stored file (when there is one), then the document row.
    /// </summary>
    public async Task DeleteDocumentAsync(Guid documentId, Guid organizationId)
    {
        var document = await _documentRepository.GetDocumentByIdAsync(documentId, organizationId);
        if (document != null && document.DocumentPath != null)
            await _fileService.DeleteDocumentAsync(document.OrganizationId, await GetOfficeNameAsync(document.OfficeId, organizationId), document.DocumentPath);

        await _documentRepository.DeleteDocumentByIdAsync(documentId, organizationId);
    }
    #endregion

    #region Helpers
    private async Task<string?> GetOfficeNameAsync(int? officeId, Guid organizationId)
    {
        if (!officeId.HasValue)
            return null;
        var office = await _organizationRepository.GetOfficeByIdAsync(officeId.Value, organizationId);
        return office?.Name;
    }
    #endregion
}
