using RentAll.Api.Dtos.Accounting.ReconcileDraft;

namespace RentAll.Api.Controllers;

public partial class AccountingController
{
    #region Get

    [HttpGet("reconcile-draft/office/{officeId:int}/account/{accountId:int}")]
    public async Task<IActionResult> GetReconcileDraftByAccountId(int officeId, int accountId)
    {
        if (officeId <= 0)
            return BadRequest("Office is required.");

        if (accountId <= 0)
            return BadRequest("Account is required.");

        if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == officeId))
            return BadRequest("You do not have access to this office. Please contact your administrator.");

        try
        {
            var reconcileDraft = await _accountingRepository.GetReconcileDraftByAccountIdAsync(CurrentOrganizationId, officeId, accountId);
            if (reconcileDraft == null)
                return Ok(null);

            return Ok(new ReconcileDraftResponseDto(reconcileDraft));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting reconcile draft for account {AccountId}", accountId);
            return ServerError("The saved reconciliation could not be loaded.");
        }
    }

    #endregion

    #region Put

    [HttpPut("reconcile-draft")]
    public async Task<IActionResult> SaveReconcileDraft([FromBody] SaveReconcileDraftDto dto)
    {
        if (dto == null)
            return BadRequest("Reconcile draft information is required.");

        var (isValid, errorMessage) = dto.IsValid(CurrentOfficeAccess);
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid reconcile draft data.");

        try
        {
            var chartOfAccount = await _accountingRepository.GetChartOfAccountByIdAsync(CurrentOrganizationId, dto.OfficeId, dto.AccountId);
            if (chartOfAccount == null)
                return NotFound("The account could not be found. Please refresh the page and try again.");

            var reconcileDraft = await _accountingRepository.UpsertReconcileDraftAsync(dto.ToModel(CurrentOrganizationId));
            return Ok(new ReconcileDraftResponseDto(reconcileDraft));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving reconcile draft for account {AccountId}", dto.AccountId);
            return ServerError("The reconciliation could not be saved.");
        }
    }

    #endregion
}
