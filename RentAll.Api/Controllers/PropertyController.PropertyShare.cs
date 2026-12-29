using RentAll.Api.Dtos.Properties.PropertyShares;

namespace RentAll.Api.Controllers
{
    public partial class PropertyController
    {
        #region Post

        [HttpPost("{propertyId:guid}/share-link")]
        public async Task<IActionResult> CreatePropertyListingShareLinkAsync(Guid propertyId)
        {
            if (propertyId == Guid.Empty)
                return BadRequest("Property is required.");

            try
            {
                var property = await _propertyRepository.GetPropertyByIdAsync(propertyId, CurrentOrganizationId);
                if (property == null)
                    return NotFound("The property could not be found. Please refresh the page and try again.");

                var (created, token) = await _propertyManager.CreateListingShareLinkAsync(propertyId, property.OrganizationId);

                return Ok(new PropertyListingShareResponseDto
                {
                    ShareId = created.ShareId,
                    PropertyId = created.PropertyId,
                    Token = token,
                    ExpiresOn = created.ExpiresOn
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating property listing share link: {PropertyId}", propertyId);
                return ServerError("The listing link could not be created.");
            }
        }

        #endregion

        #region Delete

        [HttpDelete("{propertyId:guid}/share-link")]
        public async Task<IActionResult> RevokePropertyListingShareLinkAsync(Guid propertyId)
        {
            if (propertyId == Guid.Empty)
                return BadRequest("Property is required.");

            try
            {
                var property = await _propertyRepository.GetPropertyByIdAsync(propertyId, CurrentOrganizationId);
                if (property == null)
                    return NotFound("The property could not be found. Please refresh the page and try again.");

                await _propertyRepository.RevokePropertyListingShareByPropertyIdAsync(propertyId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error revoking property listing share link: {PropertyId}", propertyId);
                return ServerError("The listing link could not be removed.");
            }
        }

        #endregion

    }
}
