using RentAll.Api.Dtos.Accounting.Reconcile;

namespace RentAll.Api.Controllers;

public partial class AccountingController
{
    #region Get

    [HttpGet("reconcile/office/{officeId:int}/account/{accountId:int}")]
    public async Task<IActionResult> GetReconcilesByAccountId(int officeId, int accountId)
    {
        if (officeId <= 0)
            return BadRequest("Office is required.");

        if (accountId <= 0)
            return BadRequest("Account is required.");

        if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == officeId))
            return BadRequest("You do not have access to this office. Please contact your administrator.");

        try
        {
            var reconciles = await _accountingRepository.GetReconcilesByAccountIdAsync(CurrentOrganizationId, officeId, accountId);
            return Ok(reconciles.Select(r => new ReconcileResponseDto(r)).ToList());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting reconciles for account {AccountId}", accountId);
            return ServerError("The reconciliations could not be loaded.");
        }
    }

    [HttpGet("reconcile/office/{officeId:int}/reconcileId/{reconcileId:int}")]
    public async Task<IActionResult> GetReconcileById(int officeId, int reconcileId)
    {
        if (officeId <= 0)
            return BadRequest("Office is required.");

        if (reconcileId <= 0)
            return BadRequest("Reconciliation is required.");

        if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == officeId))
            return BadRequest("You do not have access to this office. Please contact your administrator.");

        try
        {
            var reconcile = await _accountingRepository.GetReconcileByIdAsync(reconcileId, CurrentOrganizationId, officeId);
            if (reconcile == null)
                return NotFound("The reconciliation could not be found. Please refresh the page and try again.");

            return Ok(new ReconcileResponseDto(reconcile));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting reconcile {ReconcileId}", reconcileId);
            return ServerError("The reconciliation could not be loaded.");
        }
    }

    #endregion

    #region Post

    [HttpPost("reconcile")]
    public async Task<IActionResult> CreateReconcile([FromBody] CreateReconcileDto dto)
    {
        if (dto == null)
            return BadRequest("Reconcile information is required.");

        var (isValid, errorMessage) = dto.IsValid(CurrentOfficeAccess);
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid reconcile data.");

        try
        {
            var chartOfAccount = await _accountingRepository.GetChartOfAccountByIdAsync(CurrentOrganizationId, dto.OfficeId, dto.AccountId);
            if (chartOfAccount == null)
                return NotFound("The account could not be found. Please refresh the page and try again.");

            var reconcile = await _accountingRepository.CreateReconcileAsync(dto.ToModel(CurrentOrganizationId));
            return Ok(new ReconcileResponseDto(reconcile));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating reconcile for account {AccountId}", dto.AccountId);
            return ServerError("The reconciliation could not be saved.");
        }
    }

    #endregion

    #region Put

    [HttpPut("reconcile")]
    public async Task<IActionResult> UpdateReconcile([FromBody] UpdateReconcileDto dto)
    {
        if (dto == null)
            return BadRequest("Reconcile information is required.");

        var (isValid, errorMessage) = dto.IsValid(CurrentOfficeAccess);
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid reconcile data.");

        try
        {
            var existing = await _accountingRepository.GetReconcileByIdAsync(dto.ReconcileId, CurrentOrganizationId, dto.OfficeId);
            if (existing == null)
                return NotFound("The reconciliation could not be found. Please refresh the page and try again.");

            var chartOfAccount = await _accountingRepository.GetChartOfAccountByIdAsync(CurrentOrganizationId, dto.OfficeId, dto.AccountId);
            if (chartOfAccount == null)
                return NotFound("The account could not be found. Please refresh the page and try again.");

            var reconcile = await _accountingRepository.UpdateReconcileByIdAsync(dto.ToModel(CurrentOrganizationId));
            return Ok(new ReconcileResponseDto(reconcile));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating reconcile {ReconcileId}", dto.ReconcileId);
            return ServerError("The reconciliation could not be saved.");
        }
    }

    #endregion

    #region Delete

    [HttpDelete("reconcile/office/{officeId:int}/account/{accountId:int}/last")]
    public async Task<IActionResult> RemoveLastReconcile(int officeId, int accountId)
    {
        if (officeId <= 0)
            return BadRequest("Office is required.");

        if (accountId <= 0)
            return BadRequest("Account is required.");

        if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == officeId))
            return BadRequest("You do not have access to this office. Please contact your administrator.");

        try
        {
            var latestReconcile = await _accountingManager.RemoveLastReconcileAsync(CurrentOrganizationId, officeId, accountId);
            return Ok(latestReconcile == null ? null : new ReconcileResponseDto(latestReconcile));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing last reconcile for account {AccountId}", accountId);
            return ServerError("The last reconciliation could not be undone.");
        }
    }

    [HttpDelete("reconcile/office/{officeId:int}/reconcileId/{reconcileId:int}")]
    public async Task<IActionResult> DeleteReconcileById(int officeId, int reconcileId)
    {
        if (officeId <= 0)
            return BadRequest("Office is required.");

        if (reconcileId <= 0)
            return BadRequest("Reconciliation is required.");

        if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == officeId))
            return BadRequest("You do not have access to this office. Please contact your administrator.");

        try
        {
            var existing = await _accountingRepository.GetReconcileByIdAsync(reconcileId, CurrentOrganizationId, officeId);
            if (existing == null)
                return NotFound("The reconciliation could not be found. Please refresh the page and try again.");

            await _accountingRepository.DeleteReconcileByIdAsync(reconcileId, CurrentOrganizationId, officeId);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting reconcile {ReconcileId}", reconcileId);
            return ServerError("The reconciliation could not be deleted.");
        }
    }

    #endregion
}
