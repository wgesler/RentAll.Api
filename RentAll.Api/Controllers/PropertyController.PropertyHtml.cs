
namespace RentAll.Api.Controllers
{
    public partial class PropertyController
    {

        #region Get

        [HttpGet("property-html/{propertyId}")]
        public async Task<IActionResult> GetPropertyHtmlByPropertyId(Guid propertyId)
        {
            if (propertyId == Guid.Empty)
                return BadRequest("Property is required.");

            try
            {
                // Verify property belongs to organization
                var property = await _propertyRepository.GetPropertyByIdAsync(propertyId, CurrentOrganizationId);
                if (property == null)
                    return NotFound("The property could not be found. Please refresh the page and try again.");

                var propertyHtml = await _propertyRepository.GetPropertyHtmlByPropertyIdAsync(propertyId, CurrentOrganizationId);
                if (propertyHtml == null)
                    return NotFound("The property document could not be found. Please refresh the page and try again.");

                return Ok(new PropertyHtmlResponseDto(propertyHtml));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting property HTML by Property ID: {PropertyId}", propertyId);
                return ServerError("The letter could not be loaded.");
            }
        }

        #endregion

        #region Post

        [HttpPost("property-html")]
        public async Task<IActionResult> Create([FromBody] CreatePropertyHtmlDto dto)
        {
            if (dto == null)
                return BadRequest("Document content is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                // Verify property belongs to organization
                var property = await _propertyRepository.GetPropertyByIdAsync(dto.PropertyId, CurrentOrganizationId);
                if (property == null)
                    return NotFound("The property could not be found. Please refresh the page and try again.");

                var propertyHtml = dto.ToModel(CurrentUser);
                var createdPropertyHtml = await _propertyRepository.CreatePropertyHtmlAsync(propertyHtml);

                var response = new PropertyHtmlResponseDto(createdPropertyHtml);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating property HTML");
                return ServerError("The letter could not be saved.");
            }
        }

        #endregion

        #region Put

        [HttpPut("property-html")]
        public async Task<IActionResult> Update([FromBody] UpdatePropertyHtmlDto dto)
        {
            if (dto == null)
                return BadRequest("Document content is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                // Check if HTML exists
                var existing = await _propertyRepository.GetPropertyHtmlByPropertyIdAsync(dto.PropertyId, CurrentOrganizationId);
                if (existing == null)
                    return NotFound("The property document could not be found. Please refresh the page and try again.");

                var propertyHtml = dto.ToModel(CurrentUser, CurrentOrganizationId);
                var updatedPropertyHtml = await _propertyRepository.UpdatePropertyHtmlByIdAsync(propertyHtml);
                return Ok(new PropertyHtmlResponseDto(updatedPropertyHtml));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating property HTML: {PropertyId}", dto.PropertyId);
                return ServerError("The letter could not be saved.");
            }
        }

        #endregion

        #region Delete

        [HttpDelete("property-html/property/{propertyId}")]
        public async Task<IActionResult> GetPropertyHtmlByPropertyIdAsync(Guid propertyId)
        {
            if (propertyId == Guid.Empty)
                return BadRequest("Property is required.");

            try
            {
                // Verify property belongs to organization
                var property = await _propertyRepository.GetPropertyByIdAsync(propertyId, CurrentOrganizationId);
                if (property == null)
                    return NotFound("The property could not be found. Please refresh the page and try again.");

                // Check if HTML exists 
                var propertyHtml = await _propertyRepository.GetPropertyHtmlByPropertyIdAsync(propertyId, CurrentOrganizationId);
                if (propertyHtml == null)
                    return NotFound("The property document could not be found. Please refresh the page and try again.");

                await _propertyRepository.DeletePropertyHtmlByPropertyIdAsync(propertyId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting property HTML: {PropertyId}", propertyId);
                return ServerError("The letter could not be deleted.");
            }
        }

        #endregion

    }
}
