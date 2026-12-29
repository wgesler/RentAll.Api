using RentAll.Api.Dtos.Maintenances.Appliances;

namespace RentAll.Api.Controllers;

public partial class MaintenanceController
{
    #region Get
    [HttpGet("appliance/{propertyId:guid}")]
    public async Task<IActionResult> GetAppliancesByPropertyId(Guid propertyId)
    {
        if (propertyId == Guid.Empty)
            return BadRequest("Property is required.");

        try
        {
            var maintenance = await _maintenanceRepository.GetMaintenanceByPropertyIdAsync(propertyId, CurrentOrganizationId, CurrentOfficeAccess);
            if (maintenance == null || maintenance.IsDeleted)
                return NotFound("The maintenance record for this property could not be found. Please refresh the page and try again.");

            var records = await _maintenanceRepository.GetAppliancesByPropertyIdAsync(propertyId);
            var officeName = maintenance.OfficeName;
            var response = new List<ApplianceResponseDto>();
            foreach (var o in records)
            {
                var item = new ApplianceResponseDto(o);
                item.DecalFileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(
                    CurrentOrganizationId, officeName, o.DecalPath, ImageType.ApplianceDecal);
                response.Add(item);
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting appliances for maintenance: {PropertyId}", propertyId);
            return ServerError("The appliances could not be loaded.");
        }
    }

    [HttpGet("appliance/{applianceId:int}")]
    public async Task<IActionResult> GetApplianceById(int applianceId)
    {
        if (applianceId <= 0)
            return BadRequest("Appliance is required.");

        try
        {
            var record = await _maintenanceRepository.GetApplianceByIdAsync(applianceId);
            if (record == null)
                return NotFound("The appliance could not be found. Please refresh the page and try again.");

            var maintenance = await _maintenanceRepository.GetMaintenanceByPropertyIdAsync(record.PropertyId, CurrentOrganizationId, CurrentOfficeAccess);
            if (maintenance == null || maintenance.IsDeleted)
                return NotFound("The appliance could not be found. Please refresh the page and try again.");

            var response = new ApplianceResponseDto(record);
            response.DecalFileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(
                CurrentOrganizationId, maintenance.OfficeName, record.DecalPath, ImageType.ApplianceDecal);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting appliance by ID: {ApplianceId}", applianceId);
            return ServerError("The appliance could not be loaded.");
        }
    }
    #endregion

    #region Post
    [HttpPost("appliance")]
    public async Task<IActionResult> CreateAppliance([FromBody] CreateApplianceDto dto)
    {
        if (dto == null)
            return BadRequest("Appliance information is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var maintenance = await _maintenanceRepository.GetMaintenanceByPropertyIdAsync(dto.PropertyId, CurrentOrganizationId, CurrentOfficeAccess);
            if (maintenance == null || maintenance.IsDeleted)
                return NotFound("The maintenance record for this property could not be found. Please refresh the page and try again.");

            var appliance = dto.ToModel();
            appliance.DecalPath = await _fileAttachmentHelper.SaveImageIfPresentAsync(
                CurrentOrganizationId, maintenance.OfficeName, dto.DecalFileDetails, ImageType.ApplianceDecal, maintenance.PropertyCode);

            var created = await _maintenanceRepository.CreateApplianceAsync(appliance);
            var response = new ApplianceResponseDto(created);
            response.DecalFileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(
                CurrentOrganizationId, maintenance.OfficeName, created.DecalPath, ImageType.ApplianceDecal);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating appliance");
            return ServerError("The appliance could not be saved.");
        }
    }
    #endregion

    #region Put
    [HttpPut("appliance")]
    public async Task<IActionResult> UpdateAppliance([FromBody] UpdateApplianceDto dto)
    {
        if (dto == null)
            return BadRequest("Appliance information is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var maintenance = await _maintenanceRepository.GetMaintenanceByPropertyIdAsync(dto.PropertyId, CurrentOrganizationId, CurrentOfficeAccess);
            if (maintenance == null || maintenance.IsDeleted)
                return NotFound("The maintenance record for this property could not be found. Please refresh the page and try again.");

            var existing = await _maintenanceRepository.GetApplianceByIdAsync(dto.ApplianceId);
            if (existing == null)
                return NotFound("The appliance could not be found. Please refresh the page and try again.");

            var appliance = dto.ToModel();
            appliance.DecalPath = await _fileAttachmentHelper.ResolveImagePathForUpdateAsync(CurrentOrganizationId,
                maintenance.OfficeName, dto.DecalFileDetails, ImageType.ApplianceDecal, existing.DecalPath, dto.DecalPath, maintenance.PropertyCode);

            var updated = await _maintenanceRepository.UpdateApplianceAsync(appliance);
            var response = new ApplianceResponseDto(updated);
            response.DecalFileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(
                CurrentOrganizationId, maintenance.OfficeName, updated.DecalPath, ImageType.ApplianceDecal);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating appliance: {ApplianceId}", dto.ApplianceId);
            return ServerError("The appliance could not be saved.");
        }
    }
    #endregion

    #region Delete
    [HttpDelete("appliance/{applianceId:int}")]
    public async Task<IActionResult> DeleteApplianceByIdAsync(int applianceId)
    {
        if (applianceId <= 0)
            return BadRequest("Appliance is required.");

        try
        {
            var existing = await _maintenanceRepository.GetApplianceByIdAsync(applianceId);
            if (existing != null)
            {
                var maintenance = await _maintenanceRepository.GetMaintenanceByPropertyIdAsync(existing.PropertyId, CurrentOrganizationId, CurrentOfficeAccess);
                if (!string.IsNullOrWhiteSpace(existing.DecalPath))
                    await _fileService.DeleteImageAsync(CurrentOrganizationId, maintenance?.OfficeName, existing.DecalPath, ImageType.ApplianceDecal);
            }

            await _maintenanceRepository.DeleteApplianceByIdAsync(applianceId);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting appliance: {ApplianceId}", applianceId);
            return ServerError("The appliance could not be deleted.");
        }
    }
    #endregion
}
