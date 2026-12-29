
namespace RentAll.Api.Controllers
{
    public partial class OrganizationController
    {
        #region Get

        [HttpGet("color")]
        public async Task<IActionResult> GetAllColors()
        {
            try
            {
                var colors = await _organizationRepository.GetColorsByOrganizationIdAsync(CurrentOrganizationId);
                var response = colors.Select(c => new ColorResponseDto(c));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all colors");
                return ServerError("The colors could not be loaded.");
            }
        }

        [HttpGet("color/{colorId}")]
        public async Task<IActionResult> GetColorById(int colorId)
        {
            if (colorId < 0)
                return BadRequest("Please select a valid color.");

            var color = await _organizationRepository.GetColorByIdAsync(colorId, CurrentOrganizationId);
            if (color == null)
                return NotFound("The color could not be found. Please refresh the page and try again.");

            var response = new ColorResponseDto(color);
            return Ok(response);
        }

        #endregion

        #region Put

        [HttpPut("color")]
        public async Task<IActionResult> UpdateColor([FromBody] UpdateColorDto dto)
        {
            if (dto == null)
                return BadRequest("Color information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            var existingColor = dto.ToModel();

            await _organizationRepository.UpdateColorByIdAsync(existingColor);
            return Ok();
        }

        [HttpPut("color/status-enabled")]
        public async Task<IActionResult> UpdateStatusEnabled([FromBody] UpdateStatusEnabledDto dto)
        {
            if (dto == null)
                return BadRequest("Status setting is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var updated = await _organizationRepository.UpdateReservationStatusSettingAsync(CurrentOrganizationId, dto.ReservationStatusId, dto.StatusEnabled);
                if (updated == null)
                    return NotFound("The reservation status setting could not be found. Please refresh the page and try again.");

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating reservation status setting");
                return ServerError("The reservation status could not be saved.");
            }
        }

        #endregion

    }
}
