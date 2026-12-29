using RentAll.Api.Dtos.Accounting.Deposits;

namespace RentAll.Api.Controllers;

public partial class AccountingController
{
    #region Get

    [HttpPost("deposit/search")]
    public async Task<IActionResult> SearchDeposits([FromBody] GetDepositsDto dto)
    {
        if (dto == null)
            return BadRequest("Deposit search criteria is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var criteria = dto.ToCriteria(CurrentOrganizationId);
            var records = await _accountingRepository.GetDepositsByCriteriaAsync(criteria);
            var response = records.Select(o => new DepositResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching deposits");
            return ServerError("The deposits could not be loaded.");
        }
    }

    [HttpGet("deposit")]
    public async Task<IActionResult> GetAllDeposits()
    {
        try
        {
            var records = await _accountingRepository.GetDepositsByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
            var response = records.Select(o => new DepositResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting deposits");
            return ServerError("The deposits could not be loaded.");
        }
    }

    [HttpGet("deposit/office/{officeId:int}")]
    public async Task<IActionResult> GetDepositsByOfficeId(int officeId)
    {
        if (officeId <= 0)
            return BadRequest("Office is required.");

        try
        {
            var officeAccess = officeId.ToString();
            var records = await _accountingRepository.GetDepositsByOfficeIdsAsync(CurrentOrganizationId, officeAccess);
            var response = records.Select(o => new DepositResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting deposits");
            return ServerError("The deposits could not be loaded.");
        }
    }

    [HttpGet("deposit/property/{propertyId:guid}")]
    public async Task<IActionResult> GetDepositsByPropertyId(Guid propertyId)
    {
        if (propertyId == Guid.Empty)
            return BadRequest("Property is required.");

        try
        {
            var records = await _accountingRepository.GetDepositsByPropertyIdAsync(propertyId, CurrentOrganizationId, CurrentOfficeAccess);
            var response = records.Select(o => new DepositResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting deposits for property: {PropertyId}", propertyId);
            return ServerError("The deposits could not be loaded.");
        }
    }

    [HttpGet("deposit/{depositId:guid}")]
    public async Task<IActionResult> GetDepositById(Guid depositId)
    {
        if (depositId == Guid.Empty)
            return BadRequest("Deposit is required.");

        try
        {
            var record = await _accountingRepository.GetDepositByIdAsync(depositId, CurrentOrganizationId);
            if (record == null)
                return NotFound("The deposit could not be found. Please refresh the page and try again.");

            var response = new DepositResponseDto(record);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting deposit by ID: {DepositId}", depositId);
            return ServerError("The deposit could not be loaded.");
        }
    }

    #endregion

    #region Post

    [HttpPost("deposit")]
    public async Task<IActionResult> CreateDeposit([FromBody] CreateDepositDto dto)
    {
        if (dto == null)
            return BadRequest("Deposit information is required.");

        if (dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("You do not have access to this organization. Please contact your administrator.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        var periodCheck = await RefuseIfAccountingPeriodClosedAsync(_accountingRepository, CurrentOrganizationId, dto.OfficeId, dto.AccountingPeriod, "create the deposit");
        if (periodCheck != null)
            return periodCheck;

        try
        {
            var depositCode = await _organizationManager.GenerateEntityCodeAsync(dto.OrganizationId, EntityType.Deposit);
            if (string.IsNullOrWhiteSpace(depositCode))
                return ServerError("The deposit number could not be created.");

            var deposit = dto.ToModel(depositCode, CurrentUser);
            var created = await _accountingManager.CreateDepositAsync(deposit, CurrentUser);

            var response = new DepositResponseDto(created);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating deposit");
            return ServerError("The deposit could not be saved.");
        }
    }

    #endregion

    #region Put

    [HttpPut("deposit")]
    public async Task<IActionResult> UpdateDeposit([FromBody] UpdateDepositDto dto)
    {
        if (dto == null)
            return BadRequest("Deposit information is required.");

        if (dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("You do not have access to this organization. Please contact your administrator.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var existing = await _accountingRepository.GetDepositByIdAsync(dto.DepositId, CurrentOrganizationId);
            if (existing == null)
                return NotFound("The deposit could not be found. Please refresh the page and try again.");

            var postingStatusCheck = RefuseIfDocumentUpdateNotAllowed(existing.PostingStatusId, "deposit");
            if (postingStatusCheck != null)
                return postingStatusCheck;

            var deposit = dto.ToModel(CurrentUser);
            var updated = await _accountingManager.UpdateDepositAsync(deposit, CurrentUser);
            var response = new DepositResponseDto(updated);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating deposit: {DepositId}", dto.DepositId);
            return ServerError("The deposit could not be saved.");
        }
    }

    #endregion

    #region Delete

    [HttpDelete("deposit/{depositId:guid}")]
    public async Task<IActionResult> DeleteDepositById(Guid depositId)
    {
        if (depositId == Guid.Empty)
            return BadRequest("Deposit is required.");

        try
        {
            var deposit = await _accountingRepository.GetDepositByIdAsync(depositId, CurrentOrganizationId);
            if (deposit == null)
                return NotFound("The deposit could not be found. Please refresh the page and try again.");

            var postingStatusCheck = RefuseIfDocumentDeleteNotAllowed(deposit.PostingStatusId, "deposit");
            if (postingStatusCheck != null)
                return postingStatusCheck;

            await _accountingManager.DeleteDepositAsync(depositId, CurrentOrganizationId, CurrentUser);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting deposit: {DepositId}", depositId);
            return ServerError("The deposit could not be deleted.");
        }
    }

    #endregion
}
