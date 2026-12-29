namespace RentAll.Api.Controllers;

public partial class LeadController
{
    [HttpGet("owners/html/{propertyId:guid}")]
    public async Task<IActionResult> GetOwnerHtmlByPropertyIdAsync(Guid propertyId)
    {
        if (propertyId == Guid.Empty)
            return BadRequest("Property is required.");

        try
        {
            var property = await _propertyRepository.GetPropertyByIdAsync(propertyId, CurrentOrganizationId);
            if (property == null)
                return NotFound("The property could not be found. Please refresh the page and try again.");

            var ownerHtml = await _leadRepository.GetOwnerHtmlByPropertyIdAsync(propertyId, CurrentOrganizationId);
            if (ownerHtml == null)
                return NotFound("The owner document could not be found. Please refresh the page and try again.");

            return Ok(new OwnerHtmlResponseDto(ownerHtml));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting owner HTML by Property ID: {PropertyId}", propertyId);
            return ServerError("The owner document could not be loaded.");
        }
    }
}
