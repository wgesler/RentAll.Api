using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Models.ESignature;

namespace RentAll.Domain.Managers;

public class ESignatureManager : IESignatureManager
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IUserRepository _userRepository;
    private readonly IPdfGenerationService _pdfGenerationService;
    private readonly IDocuSignService _docuSignService;

    public ESignatureManager(IOrganizationRepository organizationRepository, IUserRepository userRepository, IPdfGenerationService pdfGenerationService, IDocuSignService docuSignService)
    {
        _organizationRepository = organizationRepository;
        _userRepository = userRepository;
        _pdfGenerationService = pdfGenerationService;
        _docuSignService = docuSignService;
    }

    #region Send For Signature
    /// <summary>
    /// Turns the HTML into a PDF and sends it to DocuSign with the office's DocuSign account and the sender's DocuSign user.
    /// ErrorMessage is set when the office is not found (nothing was sent).
    /// </summary>
    public async Task<(DocuSignEnvelopeResult? Result, string? ErrorMessage)> SendForSignatureAsync(Guid organizationId, int officeId, Guid currentUserId, string htmlContent, string fileName, string subject, IReadOnlyList<DocuSignSigner> signers, string returnUrl, string senderEmail, string senderName)
    {
        var office = await _organizationRepository.GetOfficeByIdAsync(officeId, organizationId);
        if (office == null)
            return (null, "The office could not be found. Please select an office and try again.");

        var pdfBytes = await _pdfGenerationService.ConvertHtmlToPdfAsync(htmlContent);
        var pdfFileName = string.IsNullOrWhiteSpace(fileName) ? "document.pdf" : fileName;

        var currentUser = await _userRepository.GetUserByIdsAsync(currentUserId, organizationId);
        var docuSignUserId = currentUser?.DocuSignUserId;

        var result = await _docuSignService.SendEnvelopeAsync(pdfBytes, pdfFileName, subject, signers, returnUrl, senderEmail, senderName, docuSignUserId, office.DocuSignApiAccountId, office.DocuSignBaseUri);
        return (result, null);
    }
    #endregion
}
