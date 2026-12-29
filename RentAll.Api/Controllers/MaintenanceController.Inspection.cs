using RentAll.Api.Dtos.Maintenances.Inspections;

namespace RentAll.Api.Controllers;

public partial class MaintenanceController
{
    #region Get

    [HttpGet("inspection/property/{propertyId:guid}")]
    public async Task<IActionResult> GetInspectionsByPropertyId(Guid propertyId)
    {
        if (propertyId == Guid.Empty)
            return BadRequest("Property is required.");

        try
        {
            var records = await _maintenanceRepository.GetInspectionsByPropertyIdAsync(propertyId, CurrentOrganizationId, CurrentOfficeAccess);
            var response = records.Select(o => new InspectionResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting inspection records for property: {PropertyId}", propertyId);
            return ServerError("The inspections could not be loaded.");
        }
    }

    [HttpGet("inspection/{inspectionId:int}")]
    public async Task<IActionResult> GetInspectionById(int inspectionId)
    {
        if (inspectionId <= 0)
            return BadRequest("Inspection is required.");

        try
        {
            var record = await _maintenanceRepository.GetInspectionByIdAsync(inspectionId, CurrentOrganizationId);
            if (record == null)
                return NotFound("The inspection could not be found. Please refresh the page and try again.");

            var response = new InspectionResponseDto(record);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting inspection record by ID: {InspectionId}", inspectionId);
            return ServerError("The inspection could not be loaded.");
        }
    }

    #endregion

    #region Post

    [HttpPost("inspection")]
    public async Task<IActionResult> CreateInspection([FromBody] CreateInspectionDto dto)
    {
        if (dto == null)
            return BadRequest("Inspection information is required.");

        if (dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("You do not have access to this organization. Please contact your administrator.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        InspectionResponseDto? response = null;
        try
        {
            var existingRecords = await _maintenanceRepository.GetInspectionsByPropertyIdAsync(
                dto.PropertyId,
                CurrentOrganizationId,
                CurrentOfficeAccess);
            var sameTypeActive = existingRecords.FirstOrDefault(i =>
                i.IsActive && (int)i.InspectionType == dto.InspectionTypeId);
            if (sameTypeActive != null)
            {
                sameTypeActive.IsActive = false;
                sameTypeActive.ModifiedBy = CurrentUser;
                await _maintenanceRepository.UpdateInspectionByIdAsync(sameTypeActive);
            }

            var model = dto.ToModel(CurrentUser);
            var created = await _maintenanceRepository.CreateInspectionAsync(model);
            response = new InspectionResponseDto(created);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating inspection record");
            return ServerError("The inspection could not be saved.");
        }
    }

    #endregion

    #region Put

    [HttpPut("inspection")]
    public async Task<IActionResult> UpdateInspection([FromBody] UpdateInspectionDto dto)
    {
        if (dto == null)
            return BadRequest("Inspection information is required.");

        if (dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("You do not have access to this organization. Please contact your administrator.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var existing = await _maintenanceRepository.GetInspectionByIdAsync(dto.InspectionId, CurrentOrganizationId);
            if (existing == null)
                return NotFound("The inspection could not be found. Please refresh the page and try again.");

            var model = dto.ToModel(CurrentUser);
            var updated = await _maintenanceRepository.UpdateInspectionByIdAsync(model);

            var response = new InspectionResponseDto(updated);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating inspection record: {InspectionId}", dto.InspectionId);
            return ServerError("The inspection could not be saved.");
        }
    }

    #endregion

    #region Delete

    [HttpDelete("inspection/{inspectionId:int}")]
    public async Task<IActionResult> DeleteInspectionByIdAsync(int inspectionId)
    {
        if (inspectionId <= 0)
            return BadRequest("Inspection is required.");

        try
        {
            await _maintenanceRepository.DeleteInspectionByIdAsync(inspectionId, CurrentOrganizationId);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting inspection record: {InspectionId}", inspectionId);
            return ServerError("The inspection could not be deleted.");
        }
    }

    #endregion
}
