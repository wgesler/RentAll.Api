
namespace RentAll.Api.Controllers
{
    public partial class OrganizationController
    {

        #region Get

        [HttpGet("feature/{organizationId:guid}")]
        public async Task<IActionResult> GetFeaturesByOrganizationIdAsync(Guid organizationId)
        {
            try
            {
                var resolvedOrganizationId = IsSuperAdmin() ? organizationId : CurrentOrganizationId;
                if (!IsSuperAdmin() && organizationId != CurrentOrganizationId)
                    return Unauthorized();

                var features = await _organizationRepository.GetFeaturesByOrganizationIdAsync(resolvedOrganizationId);
                var response = features.Select(f => new FeatureResponseDto(f));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting features for organization: {OrganizationId}", organizationId);
                return ServerError("The features could not be loaded.");
            }
        }

        [HttpGet("feature/{featureId:int}")]
        public async Task<IActionResult> GetFeatureById(int featureId)
        {
            if (featureId <= 0)
                return BadRequest("Feature is required.");

            try
            {
                var feature = await _organizationRepository.GetFeatureByIdAsync(featureId, CurrentOrganizationId);
                if (feature == null)
                    return NotFound("The feature could not be found. Please refresh the page and try again.");

                return Ok(new FeatureResponseDto(feature));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting feature by ID: {FeatureId}", featureId);
                return ServerError("The feature could not be loaded.");
            }
        }

        #endregion

        #region Post

        [HttpPost("feature")]
        public async Task<IActionResult> CreateFeature([FromBody] FeatureCreateDto dto)
        {
            if (!IsSuperAdmin())
                return Unauthorized("You do not have access to do this. Please contact your administrator.");

            if (dto == null)
                return BadRequest("Feature information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                if (await _organizationRepository.ExistsFeatureByOrganizationAndFeatureTypeAsync(dto.OrganizationId, dto.FeatureTypeId))
                    return Conflict("This feature already exists for this organization.");

                var feature = dto.ToModel();
                var createdFeature = await _organizationRepository.CreateFeatureAsync(feature);

                var response = new FeatureResponseDto(createdFeature);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating feature");
                return ServerError("The feature could not be saved.");
            }
        }

        #endregion

        #region Put

        [HttpPut("feature")]
        public async Task<IActionResult> UpdateFeature([FromBody] FeatureUpdateDto dto)
        {
            if (!IsSuperAdmin())
                return Unauthorized("You do not have access to do this. Please contact your administrator.");

            if (dto == null)
                return BadRequest("Feature information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var existingFeature = await _organizationRepository.GetFeatureByIdAsync(dto.FeatureId, dto.OrganizationId);
                if (existingFeature == null)
                    return NotFound("The feature could not be found. Please refresh the page and try again.");

                if ((int)existingFeature.FeatureTypeId != dto.FeatureTypeId)
                {
                    if (await _organizationRepository.ExistsFeatureByOrganizationAndFeatureTypeAsync(dto.OrganizationId, dto.FeatureTypeId, dto.FeatureId))
                        return Conflict("This feature already exists for this organization.");
                }

                var feature = dto.ToModel();
                var updatedFeature = await _organizationRepository.UpdateFeatureByIdAsync(feature);
                if (WasRemovedFromPartnerProgram(existingFeature, updatedFeature))
                    await _organizationRepository.DeletePartnerSharesByOrganizationIdAsync(existingFeature.OrganizationId);

                return Ok(new FeatureResponseDto(updatedFeature));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating feature: {FeatureId}", dto.FeatureId);
                return ServerError("The feature could not be saved.");
            }
        }

        #endregion

        #region Delete

        [HttpDelete("feature/{featureId:int}")]
        public async Task<IActionResult> DeleteFeatureByIdAsync(int featureId)
        {
            if (!IsSuperAdmin())
                return Unauthorized("You do not have access to do this. Please contact your administrator.");

            if (featureId <= 0)
                return BadRequest("Feature is required.");

            try
            {
                var feature = await _organizationRepository.GetFeatureByIdAsync(featureId, CurrentOrganizationId);
                if (feature == null)
                    return NotFound("The feature could not be found. Please refresh the page and try again.");

                await _organizationRepository.DeleteFeatureByIdAsync(featureId);
                if (feature.FeatureTypeId == FeatureType.PartnerIntegration)
                    await _organizationRepository.DeletePartnerSharesByOrganizationIdAsync(feature.OrganizationId);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting feature: {FeatureId}", featureId);
                return ServerError("The feature could not be deleted.");
            }
        }

        #endregion

        private static bool WasRemovedFromPartnerProgram(Feature existingFeature, Feature updatedFeature)
        {
            var wasPartner = existingFeature.FeatureTypeId == FeatureType.PartnerIntegration;
            var isPartnerEnabled = updatedFeature.FeatureTypeId == FeatureType.PartnerIntegration && updatedFeature.HasAccess;
            return wasPartner && !isPartnerEnabled;
        }

    }
}
