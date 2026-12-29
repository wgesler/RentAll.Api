namespace RentAll.Api.Controllers;

public partial class LeadController
{
    #region Select

    [HttpGet("owners")]
    public async Task<IActionResult> GetOwnerLeadsAsync()
    {
        try
        {
            var all = await _leadRepository.GetOwnersByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
            return Ok(all.Select(o => new LeadOwnerResponseDto(o)));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting owner leads");
            return ServerError("The owner leads could not be loaded.");
        }
    }

    [HttpGet("owners/{ownerId:int}")]
    public async Task<IActionResult> GetOwnerLeadByIdAsync(int ownerId)
    {
        if (ownerId <= 0)
            return BadRequest("Owner is required.");

        try
        {
            var owner = await _leadRepository.GetOwnerByIdAsync(ownerId);
            if (owner == null)
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            if (owner.OrganizationId != CurrentOrganizationId)
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == owner.OfficeId))
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            return Ok(new LeadOwnerResponseDto(owner));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting owner lead {OwnerId}", ownerId);
            return ServerError("The owner lead could not be loaded.");
        }
    }

    #endregion

    #region Create

    [HttpPost("owners")]
    public async Task<IActionResult> CreateOwnerLeadAsync([FromBody] CreateLeadOwnerDto dto)
    {
        if (dto == null)
            return BadRequest("Owner lead information is required.");

        var (isValid, errorMessage) = dto.IsValid(CurrentOfficeAccess);
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        if (dto.AgentId.HasValue && await _organizationRepository.GetAgentByIdAsync(dto.AgentId.Value, CurrentOrganizationId) == null)
            return BadRequest("Please select a valid agent.");

        try
        {
            var created = await _leadRepository.CreateOwnerAsync(dto.ToModel(CurrentOrganizationId, CurrentUser));
            return Ok(new LeadOwnerResponseDto(created));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating owner lead");
            return ServerError("The owner lead could not be saved.");
        }
    }

    [HttpPost("owners/{ownerId:int}/share-link")]
    public async Task<IActionResult> CreateOwnerFormShareLinkAsync(int ownerId)
    {
        if (ownerId <= 0)
            return BadRequest("Owner is required.");

        try
        {
            var owner = await _leadRepository.GetOwnerByIdAsync(ownerId);
            if (owner == null)
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            if (owner.OrganizationId != CurrentOrganizationId)
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == owner.OfficeId))
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            var (created, token) = await _leadManager.CreateOwnerFormShareLinkAsync(ownerId, CurrentOrganizationId);
            return Ok(new OwnerFormShareResponseDto
            {
                ShareId = created.ShareId,
                OwnerId = created.OwnerId,
                Token = token,
                ExpiresOn = created.ExpiresOn
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating owner form share link: {OwnerId}", ownerId);
            return ServerError("The owner form share link could not be created.");
        }
    }

    #endregion

    #region Update

    [HttpPut("owners")]
    public async Task<IActionResult> UpdateOwnerLeadAsync([FromBody] UpdateLeadOwnerDto dto)
    {
        if (dto == null)
            return BadRequest("Owner lead information is required.");

        var (isValid, errorMessage) = dto.IsValid(CurrentOfficeAccess);
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        if (dto.AgentId.HasValue && await _organizationRepository.GetAgentByIdAsync(dto.AgentId.Value, CurrentOrganizationId) == null)
            return BadRequest("Please select a valid agent.");

        try
        {
            var existing = await _leadRepository.GetOwnerByIdAsync(dto.OwnerId);
            if (existing == null)
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            if (existing.OrganizationId != CurrentOrganizationId)
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == existing.OfficeId))
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            var updated = dto.ToModel(CurrentUser);
            updated.OrganizationId = existing.OrganizationId;
            var updatedResult = await _leadRepository.UpdateOwnerByIdAsync(updated);
            return Ok(new LeadOwnerResponseDto(updatedResult));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating owner lead");
            return ServerError("The owner lead could not be saved.");
        }
    }

    #endregion

    #region Delete

    [HttpDelete("owners/{ownerId:int}")]
    public async Task<IActionResult> DeleteOwnerLeadAsync(int ownerId)
    {
        if (ownerId <= 0)
            return BadRequest("Owner is required.");

        try
        {
            var existing = await _leadRepository.GetOwnerByIdAsync(ownerId);
            if (existing == null)
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            if (existing.OrganizationId != CurrentOrganizationId)
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == existing.OfficeId))
                return NotFound("The owner lead could not be found. Please refresh the page and try again.");

            await _leadRepository.DeleteOwnerByIdAsync(ownerId);
            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting owner lead {OwnerId}", ownerId);
            return ServerError("The owner lead could not be deleted.");
        }
    }

    #endregion

}
