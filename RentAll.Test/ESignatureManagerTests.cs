using Moq;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;
using RentAll.Domain.Models.ESignature;

namespace RentAll.Test;

/// <summary>
/// ESignatureManager.SendForSignatureAsync: HTML to PDF, sent to DocuSign with the office's account and the sender's DocuSign user.
/// </summary>
public class ESignatureManagerTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid CurrentUserId = Guid.NewGuid();
    private const int OfficeId = 3;

    private readonly Mock<IOrganizationRepository> _organizationRepository = new();
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IPdfGenerationService> _pdfGenerationService = new();
    private readonly Mock<IDocuSignService> _docuSignService = new();

    [Fact]
    public async Task MissingOfficeSendsNothing()
    {
        var (result, error) = await Send(fileName: "lease.pdf");

        Assert.Null(result);
        Assert.Equal("The office could not be found. Please select an office and try again.", error);
        _pdfGenerationService.Verify(p => p.ConvertHtmlToPdfAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task SendsPdfWithOfficeAccountAndSendersDocuSignUser()
    {
        var accountId = Guid.NewGuid();
        var docuSignUserId = Guid.NewGuid();
        var pdf = new byte[] { 9, 9 };
        var envelope = new DocuSignEnvelopeResult { EnvelopeId = "env-1" };
        _organizationRepository.Setup(r => r.GetOfficeByIdAsync(OfficeId, OrganizationId)).ReturnsAsync(new Office { OfficeId = OfficeId, DocuSignApiAccountId = accountId, DocuSignBaseUri = "https://demo.docusign.net" });
        _userRepository.Setup(r => r.GetUserByIdsAsync(CurrentUserId, OrganizationId)).ReturnsAsync(new User { UserId = CurrentUserId, DocuSignUserId = docuSignUserId });
        _pdfGenerationService.Setup(p => p.ConvertHtmlToPdfAsync("<p>Lease</p>")).ReturnsAsync(pdf);
        _docuSignService.Setup(d => d.SendEnvelopeAsync(pdf, "document.pdf", "Please sign", It.IsAny<IReadOnlyList<DocuSignSigner>>(), "https://return", "agent@rentall.com", "Agent", docuSignUserId, accountId, "https://demo.docusign.net", It.IsAny<CancellationToken>())).ReturnsAsync(envelope);

        var (result, error) = await Send(fileName: " ");

        Assert.Null(error);
        Assert.Same(envelope, result);
    }

    #region Private Helpers

    private Task<(DocuSignEnvelopeResult? Result, string? ErrorMessage)> Send(string fileName)
    {
        var manager = new ESignatureManager(_organizationRepository.Object, _userRepository.Object, _pdfGenerationService.Object, _docuSignService.Object);
        var signers = new List<DocuSignSigner> { new() { Email = "tenant@x.com", Name = "Tenant" } };
        return manager.SendForSignatureAsync(OrganizationId, OfficeId, CurrentUserId, "<p>Lease</p>", fileName, "Please sign", signers, "https://return", "agent@rentall.com", "Agent");
    }

    #endregion
}
