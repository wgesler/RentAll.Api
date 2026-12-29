namespace RentAll.Api.Controllers;

public partial class LeadController
{
    #region Select

    [HttpGet("owners/inventory-information/{ownerId:int}")]
    public async Task<IActionResult> GetOwnerInventoryInformationByOwnerIdAsync(int ownerId)
    {
        if (ownerId <= 0)
            return BadRequest("Owner is required.");

        try
        {
            var owner = await _leadRepository.GetOwnerByIdAsync(ownerId);
            if (owner == null || owner.OrganizationId != CurrentOrganizationId)
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == owner.OfficeId))
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            var inventoryInformation = await _leadRepository.GetOwnerInventoryInformationByOwnerIdAsync(ownerId, CurrentOrganizationId);
            if (inventoryInformation == null)
                return Ok();

            return Ok(new OwnerInventoryInformationResponseDto(inventoryInformation));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting owner inventory information by owner ID: {OwnerId}", ownerId);
            return ServerError("The property information could not be loaded.");
        }
    }

    #endregion

    #region Create

    [HttpPost("owners/inventory-information")]
    public async Task<IActionResult> CreateOwnerInventoryInformationAsync([FromBody] CreateOwnerInventoryInformationDto dto)
    {
        if (dto == null)
            return BadRequest("Owner inventory information is required.");

        dto.OrganizationId = CurrentOrganizationId;

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var owner = await _leadRepository.GetOwnerByIdAsync(dto.OwnerId);
            if (owner == null || owner.OrganizationId != CurrentOrganizationId)
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == owner.OfficeId))
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            var inventoryInformation = dto.ToModel(CurrentUser);
            var createdInventoryInformation = await _leadRepository.CreateOwnerInventoryInformationAsync(inventoryInformation);
            return Ok(new OwnerInventoryInformationResponseDto(createdInventoryInformation));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating owner inventory information");
            return ServerError("The property information could not be saved.");
        }
    }

    #endregion

    #region Update

    [HttpPut("owners/inventory-information")]
    public async Task<IActionResult> UpdateOwnerInventoryInformationAsync([FromBody] UpdateOwnerInventoryInformationDto dto)
    {
        if (dto == null)
            return BadRequest("Owner inventory information is required.");

        dto.OrganizationId = CurrentOrganizationId;

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var owner = await _leadRepository.GetOwnerByIdAsync(dto.OwnerId);
            if (owner == null || owner.OrganizationId != CurrentOrganizationId)
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == owner.OfficeId))
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            var updatedInventoryInformation = await _leadManager.UpsertOwnerInventoryInformationAsync(dto.ToModel(CurrentUser), dto.OwnerId, CurrentOrganizationId);
            return Ok(new OwnerInventoryInformationResponseDto(updatedInventoryInformation));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating owner inventory information: {OwnerId}", dto.OwnerId);
            return ServerError("The property information could not be saved.");
        }
    }

    #endregion

    #region Delete

    [HttpDelete("owners/inventory-information/{ownerId:int}")]
    public async Task<IActionResult> DeleteOwnerInventoryInformationByOwnerIdAsync(int ownerId)
    {
        if (ownerId <= 0)
            return BadRequest("Owner is required.");

        try
        {
            var owner = await _leadRepository.GetOwnerByIdAsync(ownerId);
            if (owner == null || owner.OrganizationId != CurrentOrganizationId)
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == owner.OfficeId))
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            var existing = await _leadRepository.GetOwnerInventoryInformationByOwnerIdAsync(ownerId, CurrentOrganizationId);
            if (existing == null)
                return NotFound("The owner inventory information could not be found. Please refresh the page and try again.");

            await _leadRepository.DeleteOwnerInventoryInformationByIdAsync(ownerId, CurrentOrganizationId, CurrentUser);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting owner inventory information: {OwnerId}", ownerId);
            return ServerError("The property information could not be deleted.");
        }
    }

    #endregion
}
