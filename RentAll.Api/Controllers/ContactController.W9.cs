using RentAll.Api.Dtos.Contacts;
using RentAll.Api.Services;

namespace RentAll.Api.Controllers;

public partial class ContactController
{
    [HttpPost("w9/extract")]
    public async Task<IActionResult> ExtractW9([FromBody] ExtractW9Dto dto)
    {
        if (dto == null)
            return BadRequest("W-9 file is required.");

        if (dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("You do not have access to this organization. Please contact your administrator.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        if (!_documentIntelligenceService.IsEnabled)
            return BadRequest("Automatic W-9 reading is not available. Please enter the details by hand.");

        try
        {
            var fileBytes = ReceiptDocumentExtractionHelper.GetFileBytes(dto.FileDetails!);
            var contentType = string.IsNullOrWhiteSpace(dto.FileDetails!.ContentType)
                ? "application/octet-stream"
                : dto.FileDetails.ContentType;
            var extraction = await _documentIntelligenceService.ExtractW9Async(fileBytes, contentType);
            return Ok(W9ExtractResponseDto.FromExtraction(extraction));
        }
        catch (FormatException)
        {
            return BadRequest("This W-9 file could not be read. Please choose a different file.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting W-9 for organization {OrganizationId}", dto.OrganizationId);
            return ServerError("The W-9 could not be read.");
        }
    }
}
