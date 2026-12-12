using RentAll.Domain.Models.ESignature;

namespace RentAll.Domain.Interfaces.Managers;

public interface IESignatureManager
{
    Task<(DocuSignEnvelopeResult? Result, string? ErrorMessage)> SendForSignatureAsync(Guid organizationId, int officeId, Guid currentUserId, string htmlContent, string fileName, string subject, IReadOnlyList<DocuSignSigner> signers, string returnUrl, string senderEmail, string senderName);
}
