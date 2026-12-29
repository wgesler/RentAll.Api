
namespace RentAll.Api.Controllers
{
    public partial class OrganizationController
    {

        #region Get

        [HttpGet("pricing")]
        public async Task<IActionResult> GetPricingAsync()
        {
            if (!IsSuperAdmin())
                return Unauthorized("You do not have access to do this. Please contact your administrator.");

            try
            {
                var overview = await _organizationManager.GetPricingOverviewAsync();
                return Ok(new PricingOverviewResponseDto(overview));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting pricing");
                return ServerError("The pricing could not be loaded.");
            }
        }

        #endregion

        #region Put

        [HttpPut("pricing")]
        public async Task<IActionResult> UpdatePricingAsync([FromBody] PricingUpdateDto dto)
        {
            if (!IsSuperAdmin())
                return Unauthorized("You do not have access to do this. Please contact your administrator.");

            if (dto == null)
                return BadRequest("Pricing information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var overview = await _organizationManager.UpdatePricingAsync(dto.ToModel(), CurrentUser);
                return Ok(new PricingOverviewResponseDto(overview));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating pricing");
                return ServerError("The pricing could not be saved.");
            }
        }

        #endregion

    }
}
