using RentAll.Api.Dtos.Leads.General;

namespace RentAll.Api.Controllers;

public partial class LeadController
{
    #region Get

    [HttpGet("general")]
    public async Task<IActionResult> GetGeneralLeadsAsync()
    {
        try
        {
            var all = await _leadRepository.GetGeneralsByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
            return Ok(all.Select(g => new LeadGeneralResponseDto(g)));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting general leads");
            return ServerError("The general leads could not be loaded.");
        }
    }

    [HttpGet("general/{generalId:int}")]
    public async Task<IActionResult> GetGeneralLeadByIdAsync(int generalId)
    {
        if (generalId <= 0)
            return BadRequest("General lead is required.");

        try
        {
            var lead = await _leadRepository.GetGeneralByIdAsync(generalId);
            if (lead == null)
                return NotFound("The general lead could not be found. Please refresh the page and try again.");

            return Ok(new LeadGeneralResponseDto(lead));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting general lead {GeneralId}", generalId);
            return ServerError("The general lead could not be loaded.");
        }
    }

    #endregion

    #region Post

    [HttpPost("general")]
    public async Task<IActionResult> CreateGeneralLeadAsync([FromBody] CreateLeadGeneralDto dto)
    {
        if (dto == null)
            return BadRequest("General lead information is required.");

        var (isValid, errorMessage) = dto.IsValid(CurrentOfficeAccess);
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var created = await _leadRepository.CreateGeneralAsync(dto.ToModel(CurrentOrganizationId, CurrentUser));
            return Ok(new LeadGeneralResponseDto(created));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating general lead");
            return ServerError("The general lead could not be saved.");
        }
    }

    #endregion

    #region Put

    [HttpPut("general")]
    public async Task<IActionResult> UpdateGeneralLeadAsync([FromBody] UpdateLeadGeneralDto dto)
    {
        if (dto == null)
            return BadRequest("General lead information is required.");

        var (isValid, errorMessage) = dto.IsValid(CurrentOfficeAccess);
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var existing = await _leadRepository.GetGeneralByIdAsync(dto.GeneralId);
            if (existing == null)
                return NotFound("The general lead could not be found. Please refresh the page and try again.");

            if (existing.OrganizationId != CurrentOrganizationId)
                return NotFound("The general lead could not be found. Please refresh the page and try again.");

            if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == existing.OfficeId))
                return NotFound("The general lead could not be found. Please refresh the page and try again.");

            var updated = dto.ToModel(existing.OrganizationId, CurrentUser);
            var updatedResult = await _leadRepository.UpdateGeneralByIdAsync(updated);
            return Ok(new LeadGeneralResponseDto(updatedResult));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating general lead");
            return ServerError("The general lead could not be saved.");
        }
    }

    #endregion

    #region Delete

    [HttpDelete("general/{generalId:int}")]
    public async Task<IActionResult> DeleteGeneralLeadAsync(int generalId)
    {
        if (generalId <= 0)
            return BadRequest("General lead is required.");

        try
        {
            await _leadRepository.DeleteGeneralByIdAsync(generalId);
            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting general lead {GeneralId}", generalId);
            return ServerError("The general lead could not be deleted.");
        }
    }

    #endregion
}
