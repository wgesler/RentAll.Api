namespace RentAll.Api.Controllers;

public partial class LeadController
{
    #region Select

    [HttpGet("owners/agreement-information/{ownerAgreementInformationId:guid}")]
    public async Task<IActionResult> GetOwnerAgreementInformationByIdAsync(Guid ownerAgreementInformationId)
    {
        if (ownerAgreementInformationId == Guid.Empty)
            return BadRequest("Agreement information is required.");

        try
        {
            var agreementInformation = await _leadRepository.GetOwnerAgreementInformationByIdAsync(ownerAgreementInformationId, CurrentOrganizationId);
            if (agreementInformation == null)
                return NotFound("The owner agreement information could not be found. Please refresh the page and try again.");

            return Ok(new OwnerAgreementInformationResponseDto(agreementInformation));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting owner agreement information by ID: {OwnerAgreementInformationId}", ownerAgreementInformationId);
            return ServerError("The agreement information could not be loaded.");
        }
    }

    [HttpGet("owners/agreement-information/scope")]
    public async Task<IActionResult> GetOwnerAgreementInformationByScopeAsync([FromQuery] int? officeId = null, [FromQuery] Guid? propertyId = null)
    {
        try
        {
            if (officeId.HasValue && !CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == officeId.Value))
                return NotFound("The office could not be found. Please refresh the page and try again.");

            var agreementInformation = await _leadRepository.GetOwnerAgreementInformationByScopeAsync(CurrentOrganizationId, officeId, propertyId);
            if (agreementInformation == null)
                return Ok();

            return Ok(new OwnerAgreementInformationResponseDto(agreementInformation));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting owner agreement information by scope: {OrganizationId}-{OfficeId}-{PropertyId}", CurrentOrganizationId, officeId, propertyId);
            return ServerError("The agreement information could not be loaded.");
        }
    }

    #endregion

    #region Create

    [HttpPost("owners/agreement-information")]
    public async Task<IActionResult> CreateOwnerAgreementInformationAsync([FromBody] CreateOwnerAgreementInformationDto dto)
    {
        if (dto == null)
            return BadRequest("Owner agreement information is required.");

        dto.OrganizationId = CurrentOrganizationId;

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        if (dto.OfficeId.HasValue && !CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == dto.OfficeId.Value))
            return BadRequest("You do not have access to this office. Please contact your administrator.");

        try
        {
            var agreementInformation = dto.ToModel(CurrentUser);
            var createdAgreementInformation = await _leadRepository.CreateOwnerAgreementInformationAsync(agreementInformation);
            return Ok(new OwnerAgreementInformationResponseDto(createdAgreementInformation));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating owner agreement information");
            return ServerError("The agreement information could not be saved.");
        }
    }

    #endregion

    #region Update

    [HttpPut("owners/agreement-information")]
    public async Task<IActionResult> UpdateOwnerAgreementInformationAsync([FromBody] UpdateOwnerAgreementInformationDto dto)
    {
        if (dto == null)
            return BadRequest("Owner agreement information is required.");

        dto.OrganizationId = CurrentOrganizationId;

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        if (dto.OfficeId.HasValue && !CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == dto.OfficeId.Value))
            return BadRequest("You do not have access to this office. Please contact your administrator.");

        try
        {
            var updatedAgreementInformation = await _leadManager.UpsertOwnerAgreementInformationAsync(dto.ToModel(CurrentUser), CurrentOrganizationId);
            return Ok(new OwnerAgreementInformationResponseDto(updatedAgreementInformation));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating owner agreement information: {OrganizationId}-{OfficeId}-{PropertyId}", dto.OrganizationId, dto.OfficeId, dto.PropertyId);
            return ServerError("The agreement information could not be saved.");
        }
    }

    #endregion

    #region Delete

    [HttpDelete("owners/agreement-information/{ownerAgreementInformationId:guid}")]
    public async Task<IActionResult> DeleteOwnerAgreementInformationByIdAsync(Guid ownerAgreementInformationId)
    {
        if (ownerAgreementInformationId == Guid.Empty)
            return BadRequest("Agreement information is required.");

        try
        {
            var existing = await _leadRepository.GetOwnerAgreementInformationByIdAsync(ownerAgreementInformationId, CurrentOrganizationId);
            if (existing == null)
                return NotFound("The owner agreement information could not be found. Please refresh the page and try again.");

            await _leadRepository.DeleteOwnerAgreementInformationByIdAsync(ownerAgreementInformationId, CurrentOrganizationId, CurrentUser);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting owner agreement information: {OwnerAgreementInformationId}", ownerAgreementInformationId);
            return ServerError("The agreement information could not be deleted.");
        }
    }

    #endregion
}
