
namespace RentAll.Api.Controllers
{
    public partial class OrganizationController
    {

        #region Get

        [HttpGet("area")]
        public async Task<IActionResult> GetAllAreas()
        {
            try
            {
                var areas = await _organizationRepository.GetAreasByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
                var response = areas.Select(a => new AreaResponseDto(a));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all areas");
                return ServerError("The areas could not be loaded.");
            }
        }

        [HttpGet("area/{areaId}")]
        public async Task<IActionResult> GetAreaById(int areaId)
        {
            if (areaId <= 0)
                return BadRequest("Area is required.");

            try
            {
                var area = await _organizationRepository.GetAreaByIdAsync(areaId, CurrentOrganizationId);
                if (area == null)
                    return NotFound("The area could not be found. Please refresh the page and try again.");

                return Ok(new AreaResponseDto(area));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting area by ID: {AreaId}", areaId);
                return ServerError("The area could not be loaded.");
            }
        }

        #endregion

        #region Post

        [HttpPost("area")]
        public async Task<IActionResult> CreateArea([FromBody] AreaCreateDto dto)
        {
            if (dto == null)
                return BadRequest("Area information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                if (await _organizationRepository.ExistsAreaByCodeAsync(dto.AreaCode, CurrentOrganizationId, dto.OfficeId))
                    return Conflict("This area code already exists. Please enter a different one.");

                var area = dto.ToModel();
                var createdArea = await _organizationRepository.CreateAreaAsync(area);

                var response = new AreaResponseDto(createdArea);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating area");
                return ServerError("The area could not be saved.");
            }
        }

        #endregion

        #region Put

        [HttpPut("area")]
        public async Task<IActionResult> UpdateArea([FromBody] AreaUpdateDto dto)
        {
            if (dto == null)
                return BadRequest("Area information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var existingArea = await _organizationRepository.GetAreaByIdAsync(dto.AreaId, CurrentOrganizationId);
                if (existingArea == null)
                    return NotFound("The area could not be found. Please refresh the page and try again.");

                // Check if AgentCode is being changed and if the new code already exists
                if (existingArea.AreaCode != dto.AreaCode)
                {
                    if (await _organizationRepository.ExistsAreaByCodeAsync(dto.AreaCode, CurrentOrganizationId, dto.OfficeId))
                        return Conflict("This area code already exists. Please enter a different one.");
                }

                var area = dto.ToModel();
                var updatedArea = await _organizationRepository.UpdateAreaByIdAsync(area);
                return Ok(new AreaResponseDto(updatedArea));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating area: {AreaId}", dto.AreaId);
                return ServerError("The area could not be saved.");
            }
        }

        #endregion

        #region Delete

        [HttpDelete("area/{areaId}")]
        public async Task<IActionResult> DeleteAreaByIdAsync(int areaId)
        {
            if (areaId <= 0)
                return BadRequest("Area is required.");

            try
            {
                var area = await _organizationRepository.GetAreaByIdAsync(areaId, CurrentOrganizationId);
                if (area == null)
                    return NotFound("The area could not be found. Please refresh the page and try again.");

                await _organizationRepository.DeleteAreaByIdAsync(areaId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting area: {AreaId}", areaId);
                return ServerError("The area could not be deleted.");
            }
        }

        #endregion

    }
}
