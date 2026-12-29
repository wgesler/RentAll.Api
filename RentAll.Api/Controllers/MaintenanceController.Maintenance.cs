using RentAll.Api.Dtos.Maintenances.Maintenances;

namespace RentAll.Api.Controllers;

public partial class MaintenanceController
{
    #region Get

    [HttpGet("list")]
    public async Task<IActionResult> GetMaintenanceListByOfficeIdsAsync()
    {
        try
        {
            var records = await _maintenanceRepository.GetMaintenanceListByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
            var response = records.Select(o => new MaintenanceListResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting maintenance list by office access");
            return ServerError("The maintenance list could not be loaded.");
        }
    }

    [HttpGet("property/{propertyId:guid}")]
    public async Task<IActionResult> GetMaintenanceByPropertyIdAsync(Guid propertyId)
    {
        if (propertyId == Guid.Empty)
            return BadRequest("Property is required.");

        try
        {
            var record = await _maintenanceRepository.GetMaintenanceByPropertyIdAsync(propertyId, CurrentOrganizationId, CurrentOfficeAccess);
            if (record == null || record.IsDeleted)
                return Ok(); // This is not an error, the UI will default to blank form

            var response = new MaintenanceResponseDto(record);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting maintenance records for property: {PropertyId}", propertyId);
            return ServerError("The maintenance records could not be loaded.");
        }
    }

    [HttpGet("{maintenanceId:guid}")]
    public async Task<IActionResult> GetMaintenanceByIdAsync(Guid maintenanceId)
    {
        if (maintenanceId == Guid.Empty)
            return BadRequest("Maintenance record is required.");

        try
        {
            var record = await _maintenanceRepository.GetMaintenanceByIdAsync(maintenanceId, CurrentOrganizationId);
            if (record == null || record.IsDeleted)
                return NotFound("The maintenance record could not be found. Please refresh the page and try again.");

            var response = new MaintenanceResponseDto(record);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting maintenance record by ID: {MaintenanceId}", maintenanceId);
            return ServerError("The maintenance record could not be loaded.");
        }
    }

    #endregion

    #region Post

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateMaintenanceDto dto)
    {
        if (dto == null)
            return BadRequest("Maintenance information is required.");

        if (dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("You do not have access to this organization. Please contact your administrator.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var property = await _propertyRepository.GetPropertyByIdAsync(dto.PropertyId, CurrentOrganizationId);
            if (property == null)
                return NotFound("The property could not be found. Please refresh the page and try again.");

            var model = dto.ToModel(CurrentUser);
            var created = await _maintenanceRepository.CreateAsync(model);

            var response = new MaintenanceResponseDto(created);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating maintenance record");
            return ServerError("The maintenance record could not be saved.");
        }
    }

    #endregion

    #region Put

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateMaintenanceDto dto)
    {
        if (dto == null)
            return BadRequest("Maintenance information is required.");

        if (dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("You do not have access to this organization. Please contact your administrator.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var model = dto.ToModel(CurrentUser);
            var updated = await _maintenanceManager.UpdateByIdAsync(model, CurrentOfficeAccess);

            var response = new MaintenanceResponseDto(updated);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating maintenance record: {MaintenanceId}", dto.MaintenanceId);
            return ServerError("The maintenance record could not be saved.");
        }
    }

    #endregion

    #region Delete

    [HttpDelete("{maintenanceId:guid}")]
    public async Task<IActionResult> Delete(Guid maintenanceId, Guid propertyId)
    {
        if (maintenanceId == Guid.Empty)
            return BadRequest("Maintenance record is required.");

        try
        {
            await _maintenanceRepository.DeleteMaintenanceByIdAsync(maintenanceId, propertyId, CurrentOrganizationId);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting maintenance record: {MaintenanceId}", maintenanceId);
            return ServerError("The maintenance record could not be deleted.");
        }
    }

    #endregion
}
