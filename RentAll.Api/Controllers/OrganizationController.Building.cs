
namespace RentAll.Api.Controllers
{
    public partial class OrganizationController
    {

        #region Get

        [HttpGet("building")]
        public async Task<IActionResult> GetBuildingsByOfficeIdsAsync()
        {
            try
            {
                var buildings = await _organizationRepository.GetBuildingsByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
                var response = buildings.Select(b => new BuildingResponseDto(b));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all buildings");
                return ServerError("The buildings could not be loaded.");
            }
        }

        [HttpGet("building/{BuildingId}")]
        public async Task<IActionResult> GetBuildingById(int BuildingId)
        {
            if (BuildingId <= 0)
                return BadRequest("Building is required.");

            try
            {
                var building = await _organizationRepository.GetBuildingByIdAsync(BuildingId, CurrentOrganizationId);
                if (building == null)
                    return NotFound("The building could not be found. Please refresh the page and try again.");

                return Ok(new BuildingResponseDto(building));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting building by ID: {BuildingId}", BuildingId);
                return ServerError("The building could not be loaded.");
            }
        }

        #endregion

        #region Post

        [HttpPost("building")]
        public async Task<IActionResult> CreateBuilding([FromBody] BuildingCreateDto dto)
        {
            if (dto == null)
                return BadRequest("Building information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                if (await _organizationRepository.ExistsBuildingByCodeAsync(dto.BuildingCode, CurrentOrganizationId, dto.OfficeId))
                    return Conflict("This building code already exists. Please enter a different one.");

                var building = dto.ToModel();
                var createdBuilding = await _organizationRepository.CreateBuildingAsync(building);

                var response = new BuildingResponseDto(createdBuilding);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating building");
                return ServerError("The building could not be saved.");
            }
        }

        #endregion

        #region Put

        [HttpPut("building")]
        public async Task<IActionResult> UpdateBuilding([FromBody] BuildingUpdateDto dto)
        {
            if (dto == null)
                return BadRequest("Building information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var existingBuilding = await _organizationRepository.GetBuildingByIdAsync(dto.BuildingId, CurrentOrganizationId);
                if (existingBuilding == null)
                    return NotFound("The building could not be found. Please refresh the page and try again.");

                // Check if BuildingCode is being changed and if the new code already exists
                if (existingBuilding.BuildingCode != dto.BuildingCode)
                {
                    if (await _organizationRepository.ExistsBuildingByCodeAsync(dto.BuildingCode, CurrentOrganizationId, dto.OfficeId))
                        return Conflict("This building code already exists. Please enter a different one.");
                }

                var building = dto.ToModel();
                var updatedBuilding = await _organizationRepository.UpdateBuildingByIdAsync(building);
                return Ok(new BuildingResponseDto(updatedBuilding));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating building: {BuildingId}", dto.BuildingId);
                return ServerError("The building could not be saved.");
            }
        }

        #endregion

        #region Delete

        [HttpDelete("building/{buildingId}")]
        public async Task<IActionResult> DeleteBuildingByIdAsync(int buildingId)
        {
            if (buildingId <= 0)
                return BadRequest("Building is required.");

            try
            {
                var building = await _organizationRepository.GetBuildingByIdAsync(buildingId, CurrentOrganizationId);
                if (building == null)
                    return NotFound("The building could not be found. Please refresh the page and try again.");

                await _organizationRepository.DeleteBuildingByIdAsync(buildingId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting building: {BuildingId}", buildingId);
                return ServerError("The building could not be deleted.");
            }
        }

        #endregion

    }
}
