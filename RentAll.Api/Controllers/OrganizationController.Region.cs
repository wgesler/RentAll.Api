
namespace RentAll.Api.Controllers
{
    public partial class OrganizationController
    {

        #region Get

        [HttpGet("region")]
        public async Task<IActionResult> GetAllRegions()
        {
            try
            {
                var regions = await _organizationRepository.GetRegionsByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
                var response = regions.Select(r => new RegionResponseDto(r));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all regions");
                return ServerError("The regions could not be loaded.");
            }
        }

        [HttpGet("region/{regionId}")]
        public async Task<IActionResult> GetRegionById(int regionId)
        {
            if (regionId <= 0)
                return BadRequest("Region is required.");

            try
            {
                var region = await _organizationRepository.GetRegionByIdAsync(regionId, CurrentOrganizationId);
                if (region == null)
                    return NotFound("The region could not be found. Please refresh the page and try again.");

                return Ok(new RegionResponseDto(region));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting region by ID: {RegionId}", regionId);
                return ServerError("The region could not be loaded.");
            }
        }

        #endregion

        #region Post

        [HttpPost("region")]
        public async Task<IActionResult> CreateRegion([FromBody] RegionCreateDto dto)
        {
            if (dto == null)
                return BadRequest("Region information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                if (await _organizationRepository.ExistsRegionByCodeAsync(dto.RegionCode, CurrentOrganizationId, dto.OfficeId))
                    return Conflict("This region code already exists. Please enter a different one.");

                var region = dto.ToModel();
                var createdRegion = await _organizationRepository.CreateRegionAsync(region);

                var response = new RegionResponseDto(createdRegion);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating region");
                return ServerError("The region could not be saved.");
            }
        }

        #endregion

        #region Put

        [HttpPut("region")]
        public async Task<IActionResult> UpdateRegion([FromBody] RegionUpdateDto dto)
        {
            if (dto == null)
                return BadRequest("Region information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var existingRegion = await _organizationRepository.GetRegionByIdAsync(dto.RegionId, CurrentOrganizationId);
                if (existingRegion == null)
                    return NotFound("The region could not be found. Please refresh the page and try again.");

                if (existingRegion.RegionCode != dto.RegionCode)
                {
                    if (await _organizationRepository.ExistsRegionByCodeAsync(dto.RegionCode, CurrentOrganizationId, dto.OfficeId))
                        return Conflict("This region code already exists. Please enter a different one.");
                }

                var region = dto.ToModel();
                var updatedRegion = await _organizationRepository.UpdateRegionByIdAsync(region);
                return Ok(new RegionResponseDto(updatedRegion));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating region: {RegionId}", dto.RegionId);
                return ServerError("The region could not be saved.");
            }
        }

        #endregion

        #region Delete

        [HttpDelete("region/{regionId}")]
        public async Task<IActionResult> DeleteRegionByIdAsync(int regionId)
        {
            if (regionId <= 0)
                return BadRequest("Region is required.");

            try
            {
                var region = await _organizationRepository.GetRegionByIdAsync(regionId, CurrentOrganizationId);
                if (region == null)
                    return NotFound("The region could not be found. Please refresh the page and try again.");

                await _organizationRepository.DeleteRegionByIdAsync(regionId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting region: {RegionId}", regionId);
                return ServerError("The region could not be deleted.");
            }
        }

        #endregion

    }
}
