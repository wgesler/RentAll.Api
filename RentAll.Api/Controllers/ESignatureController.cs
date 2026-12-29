using Microsoft.AspNetCore.Authorization;
using RentAll.Api.Dtos.ESignature;
using RentAll.Domain.Interfaces.Managers;
namespace RentAll.Api.Controllers;

[ApiController]
[Route("api/esignature")]
[Authorize]
public class ESignatureController : BaseController
{
    private readonly IESignatureManager _eSignatureManager;
    private readonly ILogger<ESignatureController> _logger;

    public ESignatureController(IESignatureManager eSignatureManager, ILogger<ESignatureController> logger)
    {
        _eSignatureManager = eSignatureManager;
        _logger = logger;
    }

    [HttpPost("send-for-signature")]
    public async Task<IActionResult> SendForSignature([FromBody] SendDocumentForSignatureDto dto)
    {
        if (dto == null)
            return BadRequest(new { message = "Document information is required." });

        var (isValid, errorMessage) = dto.IsValid(CurrentOrganizationId, CurrentOfficeAccess);
        if (!isValid)
            return BadRequest(new { message = errorMessage ?? "Invalid request data." });

        try
        {
            var (result, sendError) = await _eSignatureManager.SendForSignatureAsync(CurrentOrganizationId, dto.OfficeId, CurrentUser, dto.HtmlContent, dto.FileName, dto.Subject, dto.ToSigners(), dto.ReturnUrl, dto.SenderEmail, dto.SenderName);
            if (sendError != null)
                return BadRequest(new { message = sendError });

            return Ok(new SendDocumentForSignatureResponseDto(result!));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending document for signature");
            // The screen reads the permission link from the consent message; every other DocuSign error is technical.
            var needsConsent = ex.Message.Contains("consent_required", StringComparison.OrdinalIgnoreCase);
            return StatusCode(StatusCodes.Status502BadGateway, new { message = needsConsent ? ex.Message : "The document could not be sent for signature." });
        }
    }
}
