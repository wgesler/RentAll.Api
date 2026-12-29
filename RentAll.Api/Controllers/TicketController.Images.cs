using RentAll.Api.Dtos.Tickets.Tickets;

namespace RentAll.Api.Controllers;

public partial class TicketController
{
    [HttpPost("image")]
    public async Task<IActionResult> UploadTicketImage([FromBody] UploadTicketImageDto dto)
    {
        if (dto == null)
            return BadRequest("Picture is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var office = await _organizationRepository.GetOfficeByIdAsync(dto.OfficeId, CurrentOrganizationId);
            if (office == null)
                return BadRequest("The office could not be found. Please select an office and try again.");

            var imagePath = await _fileAttachmentHelper.SaveImageIfPresentAsync(
                CurrentOrganizationId,
                office.Name,
                dto.FileDetails,
                ImageType.TicketImage);

            if (string.IsNullOrWhiteSpace(imagePath))
                return BadRequest("The picture could not be saved. Please choose a different picture.");

            return Ok(new TicketImageUploadResponseDto { ImagePath = imagePath });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading ticket image");
            return ServerError("The picture could not be saved.");
        }
    }

    [HttpGet("image")]
    public async Task<IActionResult> GetTicketImage([FromQuery] string path, [FromQuery] int officeId)
    {
        if (string.IsNullOrWhiteSpace(path) || officeId <= 0)
            return BadRequest("Picture and office are required.");

        if (!path.Contains("/ticketimage/", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Please select a valid picture.");

        try
        {
            var office = await _organizationRepository.GetOfficeByIdAsync(officeId, CurrentOrganizationId);
            if (office == null)
                return BadRequest("The office could not be found. Please select an office and try again.");

            var fileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(
                CurrentOrganizationId,
                office.Name,
                path,
                ImageType.TicketImage);

            if (fileDetails == null || string.IsNullOrWhiteSpace(fileDetails.File))
                return NotFound("The picture could not be found. Please refresh the page and try again.");

            var bytes = Convert.FromBase64String(fileDetails.File);
            return File(bytes, string.IsNullOrWhiteSpace(fileDetails.ContentType) ? "image/jpeg" : fileDetails.ContentType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading ticket image");
            return ServerError("The picture could not be loaded.");
        }
    }
}
