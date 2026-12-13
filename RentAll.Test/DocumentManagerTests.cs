using Moq;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Common;

namespace RentAll.Test;

/// <summary>
/// DocumentManager: generate a PDF document from HTML, upsert by name (restoring a deleted one), and delete with its file.
/// </summary>
public class DocumentManagerTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid CurrentUser = Guid.NewGuid();
    private static readonly byte[] Pdf = { 37, 80, 68, 70 };

    private readonly Mock<IDocumentRepository> _documentRepository = new();
    private readonly Mock<IOrganizationRepository> _organizationRepository = new();
    private readonly Mock<IFileService> _fileService = new();
    private readonly Mock<IFileAttachmentHelper> _fileAttachmentHelper = new();
    private readonly Mock<IPdfGenerationService> _pdfGenerationService = new();

    public DocumentManagerTests()
    {
        _pdfGenerationService.Setup(p => p.ConvertHtmlToPdfAsync(It.IsAny<string>(), It.IsAny<PdfOptions?>())).ReturnsAsync(Pdf);
        _organizationRepository.Setup(r => r.GetOfficeByIdAsync(3, OrganizationId)).ReturnsAsync(new Office { OfficeId = 3, Name = "Denver" });
        _documentRepository.Setup(r => r.CreateAsync(It.IsAny<Document>())).ReturnsAsync((Document d) => d);
        _documentRepository.Setup(r => r.UpdateByIdAsync(It.IsAny<Document>())).ReturnsAsync((Document d) => d);
    }

    [Fact]
    public async Task GenerateFromHtml_NewDocumentIsSavedAsPdf()
    {
        var propertyId = Guid.NewGuid();
        _fileAttachmentHelper.Setup(h => h.SaveDocumentIfPresentAsync(OrganizationId, "Denver", It.IsAny<FileDetails?>(), DocumentType.ReservationLeases)).ReturnsAsync("org/Denver/leases/lease.pdf");

        var document = await CreateManager().GenerateFromHtmlAsync(OrganizationId, CurrentUser, "<p>Lease</p>", true, "lease.pdf", 3, propertyId, null, (int)DocumentType.ReservationLeases);

        Assert.Equal("lease", document.FileName);
        Assert.Equal(".pdf", document.FileExtension);
        Assert.Equal("application/pdf", document.ContentType);
        Assert.Equal("org/Denver/leases/lease.pdf", document.DocumentPath);
        Assert.Equal(propertyId, document.PropertyId);
        Assert.Equal(CurrentUser, document.CreatedBy);
        _pdfGenerationService.Verify(p => p.ConvertHtmlToPdfAsync("<p>Lease</p>", It.Is<PdfOptions?>(o => o != null && o.Landscape)), Times.Once);
        _fileAttachmentHelper.Verify(h => h.SaveDocumentIfPresentAsync(OrganizationId, "Denver", It.Is<FileDetails?>(f => f != null && f.FileName == "lease.pdf" && f.ContentType == "application/pdf" && f.File == Convert.ToBase64String(Pdf)), DocumentType.ReservationLeases), Times.Once);
        _documentRepository.Verify(r => r.CreateAsync(It.IsAny<Document>()), Times.Once);
    }

    [Fact]
    public async Task GenerateFromHtml_SameNameReplacesAndRestores()
    {
        var existing = new Document { DocumentId = Guid.NewGuid(), OrganizationId = OrganizationId, OfficeId = 3, OfficeName = "Denver", DocumentPath = "org/Denver/leases/old.pdf", IsDeleted = true, CreatedBy = Guid.NewGuid(), CreatedOn = DateTimeOffset.UtcNow.AddDays(-5) };
        _documentRepository.Setup(r => r.GetDocumentByNameAsync("lease", OrganizationId)).ReturnsAsync(existing);
        _fileAttachmentHelper.Setup(h => h.ResolveDocumentPathForUpdateAsync(OrganizationId, "Denver", It.IsAny<FileDetails?>(), DocumentType.ReservationLeases, "org/Denver/leases/old.pdf", "org/Denver/leases/old.pdf")).ReturnsAsync("org/Denver/leases/lease.pdf");

        var document = await CreateManager().GenerateFromHtmlAsync(OrganizationId, CurrentUser, "<p>Lease</p>", false, "lease.pdf", null, null, null, (int)DocumentType.ReservationLeases);

        Assert.Equal(existing.DocumentId, document.DocumentId);
        Assert.False(document.IsDeleted);
        Assert.Equal(3, document.OfficeId);
        Assert.Equal(existing.CreatedBy, document.CreatedBy);
        Assert.Equal(existing.CreatedOn, document.CreatedOn);
        Assert.Equal(CurrentUser, document.ModifiedBy);
        Assert.Equal("org/Denver/leases/lease.pdf", document.DocumentPath);
        _documentRepository.Verify(r => r.CreateAsync(It.IsAny<Document>()), Times.Never);
    }

    [Fact]
    public async Task UpsertByName_ReplaceKeepsExistingLinksWhenNotSent()
    {
        var propertyId = Guid.NewGuid();
        var reservationId = Guid.NewGuid();
        var existing = new Document { DocumentId = Guid.NewGuid(), OrganizationId = OrganizationId, OfficeId = 3, OfficeName = "Denver", PropertyId = propertyId, ReservationId = reservationId, DocumentPath = "old.pdf", IsDeleted = true };
        _documentRepository.Setup(r => r.GetDocumentByNameAsync("w9", OrganizationId)).ReturnsAsync(existing);
        var incoming = new Document { OrganizationId = OrganizationId, FileName = "w9", FileExtension = ".pdf", ContentType = "application/pdf", DocumentType = DocumentType.Other };

        var document = await CreateManager().UpsertByNameAsync(incoming, null, CurrentUser);

        Assert.Equal(existing.DocumentId, document.DocumentId);
        Assert.Equal(3, document.OfficeId);
        Assert.Equal(propertyId, document.PropertyId);
        Assert.Equal(reservationId, document.ReservationId);
        Assert.False(document.IsDeleted);
        _fileAttachmentHelper.Verify(h => h.ResolveDocumentPathForUpdateAsync(OrganizationId, "Denver", null, DocumentType.Other, "old.pdf", null), Times.Once);
    }

    [Fact]
    public async Task UpsertByName_NewDocumentIsCreated()
    {
        _fileAttachmentHelper.Setup(h => h.SaveDocumentIfPresentAsync(OrganizationId, "Denver", It.IsAny<FileDetails?>(), DocumentType.Other)).ReturnsAsync("org/Denver/w9.pdf");
        var incoming = new Document { OrganizationId = OrganizationId, OfficeId = 3, FileName = "w9", DocumentType = DocumentType.Other };

        var document = await CreateManager().UpsertByNameAsync(incoming, new FileDetails { FileName = "w9.pdf" }, CurrentUser);

        Assert.Same(incoming, document);
        Assert.Equal("org/Denver/w9.pdf", incoming.DocumentPath);
        _documentRepository.Verify(r => r.CreateAsync(incoming), Times.Once);
    }

    [Fact]
    public async Task Delete_RemovesFileThenRow()
    {
        var documentId = Guid.NewGuid();
        _documentRepository.Setup(r => r.GetDocumentByIdAsync(documentId, OrganizationId)).ReturnsAsync(new Document { DocumentId = documentId, OrganizationId = OrganizationId, OfficeId = 3, DocumentPath = "org/Denver/lease.pdf" });

        await CreateManager().DeleteDocumentAsync(documentId, OrganizationId);

        _fileService.Verify(f => f.DeleteDocumentAsync(OrganizationId, "Denver", "org/Denver/lease.pdf"), Times.Once);
        _documentRepository.Verify(r => r.DeleteDocumentByIdAsync(documentId, OrganizationId), Times.Once);
    }

    [Fact]
    public async Task Delete_MissingDocumentStillDeletesRow()
    {
        var documentId = Guid.NewGuid();

        await CreateManager().DeleteDocumentAsync(documentId, OrganizationId);

        _fileService.Verify(f => f.DeleteDocumentAsync(It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<string>()), Times.Never);
        _documentRepository.Verify(r => r.DeleteDocumentByIdAsync(documentId, OrganizationId), Times.Once);
    }

    #region Private Helpers

    private DocumentManager CreateManager()
    {
        return new DocumentManager(_documentRepository.Object, _organizationRepository.Object, _fileService.Object, _fileAttachmentHelper.Object, _pdfGenerationService.Object);
    }

    #endregion
}
