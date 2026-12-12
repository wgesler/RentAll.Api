using RentAll.Api.Dtos.Tickets.Tickets;

namespace RentAll.Api.Controllers;

public partial class TicketController
{
    [HttpPost("image")]
    public async Task<IActionResult> UploadTicketImage([FromBody] UploadTicketImageDto dto)
    {
        if (dto == null)
            return BadRequest("Image data is required");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        try
        {
            var office = await _organizationRepository.GetOfficeByIdAsync(dto.OfficeId, CurrentOrganizationId);
            if (office == null)
                return BadRequest("Office not found");

            var imagePath = await _fileAttachmentHelper.SaveImageIfPresentAsync(
                CurrentOrganizationId,
                office.Name,
                dto.FileDetails,
                ImageType.TicketImage);

            if (string.IsNullOrWhiteSpace(imagePath))
                return BadRequest("Unable to save ticket image");

            return Ok(new TicketImageUploadResponseDto { ImagePath = imagePath });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading ticket image");
            return ServerError("An error occurred while uploading the ticket image");
        }
    }

    [HttpGet("image")]
    public async Task<IActionResult> GetTicketImage([FromQuery] string path, [FromQuery] int officeId)
    {
        if (string.IsNullOrWhiteSpace(path) || officeId <= 0)
            return BadRequest("Image path and office are required");

        if (!path.Contains("/ticketimage/", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Invalid ticket image path");

        try
        {
            var office = await _organizationRepository.GetOfficeByIdAsync(officeId, CurrentOrganizationId);
            if (office == null)
                return BadRequest("Office not found");

            var fileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(
                CurrentOrganizationId,
                office.Name,
                path,
                ImageType.TicketImage);

            if (fileDetails == null || string.IsNullOrWhiteSpace(fileDetails.File))
                return NotFound("Ticket image not found");

            var bytes = Convert.FromBase64String(fileDetails.File);
            return File(bytes, string.IsNullOrWhiteSpace(fileDetails.ContentType) ? "image/jpeg" : fileDetails.ContentType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading ticket image");
            return ServerError("An error occurred while loading the ticket image");
        }
    }
}
