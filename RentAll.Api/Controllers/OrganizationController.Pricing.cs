
namespace RentAll.Api.Controllers
{
    public partial class OrganizationController
    {

        #region Get

        [HttpGet("pricing")]
        public async Task<IActionResult> GetPricingAsync()
        {
            if (!IsSuperAdmin())
                return Unauthorized("NoAccess");

            try
            {
                var overview = await _organizationManager.GetPricingOverviewAsync();
                return Ok(new PricingResponseDto(overview));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting pricing");
                return ServerError("An error occurred while retrieving pricing");
            }
        }

        #endregion

        #region Put

        [HttpPut("pricing")]
        public async Task<IActionResult> UpdatePricingAsync([FromBody] PricingUpdateDto dto)
        {
            if (!IsSuperAdmin())
                return Unauthorized("NoAccess");

            if (dto == null)
                return BadRequest("Pricing data is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data");

            try
            {
                var overview = await _organizationManager.UpdatePricingAsync(dto.ToModel(), dto.ToFeatureModels(), CurrentUser);
                return Ok(new PricingResponseDto(overview));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating pricing");
                return ServerError("An error occurred while updating pricing");
            }
        }

        #endregion

    }
}
