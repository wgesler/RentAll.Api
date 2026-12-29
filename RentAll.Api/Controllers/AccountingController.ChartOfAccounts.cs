using RentAll.Api.Dtos.Accounting.ChartOfAccounts;

namespace RentAll.Api.Controllers
{
    public partial class AccountingController
    {
        #region Get
        [HttpGet("chart-of-account/office")]
        public async Task<IActionResult> GetChartOfAccountsByOfficeIdsAsync()
        {
            try
            {
                var accounts = await _accountingRepository.GetChartOfAccountsByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
                var response = accounts.Select(a => new ChartOfAccountResponseDto(a)).ToList();
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting chart of accounts");
                return ServerError("The accounts could not be loaded.");
            }
        }

        [HttpGet("chart-of-account/office/{officeId:int}")]
        public async Task<IActionResult> GetChartOfAccountsByOfficeIdAsync(int officeId)
        {
            try
            {
                if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == officeId))
                    return Unauthorized("You do not have access to this office's chart of accounts. Please contact your administrator.");

                var accounts = await _accountingRepository.GetChartOfAccountsByOfficeIdAsync(CurrentOrganizationId, officeId);
                var response = accounts.Select(a => new ChartOfAccountResponseDto(a)).ToList();
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting chart of accounts for office {OfficeId}", officeId);
                return ServerError("The accounts could not be loaded.");
            }
        }

        [HttpGet("chart-of-account/office/{officeId:int}/accountId/{accountId:int}")]
        public async Task<IActionResult> GetChartOfAccountByIdAsync(int officeId, int accountId)
        {
            if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == officeId))
                return Unauthorized("You do not have access to this office's chart of accounts. Please contact your administrator.");

            if (accountId < 0)
                return BadRequest("Please select a valid account.");

            try
            {
                var account = await _accountingRepository.GetChartOfAccountByIdAsync(CurrentOrganizationId, officeId, accountId);
                if (account == null)
                    return NotFound("The account could not be found. Please refresh the page and try again.");

                return Ok(new ChartOfAccountResponseDto(account));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting chart of account {AccountId}", accountId);
                return ServerError("The account could not be loaded.");
            }
        }

        [HttpGet("chart-of-account/office/{officeId:int}/accountNo/{accountNo}")]
        public async Task<IActionResult> GetChartOfAccountByAccountNoAsync(int officeId, string accountNo)
        {
            if (!CurrentOfficeAccess.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == officeId))
                return Unauthorized("You do not have access to this office's chart of accounts. Please contact your administrator.");

            if (string.IsNullOrWhiteSpace(accountNo))
                return BadRequest("Please enter a valid account number.");

            try
            {
                var account = await _accountingRepository.GetChartOfAccountByAccountNoAsync(CurrentOrganizationId, officeId, accountNo);
                if (account == null)
                    return NotFound("The account could not be found. Please refresh the page and try again.");

                return Ok(new ChartOfAccountResponseDto(account));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting chart of account by account number {AccountNo}", accountNo);
                return ServerError("The account could not be loaded.");
            }
        }
        #endregion

        #region Post
        [HttpPost("chart-of-account")]
        public async Task<IActionResult> CreateChartOfAccount([FromBody] CreateChartOfAccountDto dto)
        {
            if (dto == null)
                return BadRequest("Account information is required.");

            var (isValid, errorMessage) = dto.IsValid(CurrentOfficeAccess);
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid chart of account request.");

            try
            {
                var chartOfAccount = dto.ToModel();
                chartOfAccount.OrganizationId = CurrentOrganizationId;

                if (await _accountingRepository.ExistsChartOfAccountByAccountNoAsync(chartOfAccount.OrganizationId, chartOfAccount.OfficeId, chartOfAccount.AccountNo))
                    return BadRequest("This account number already exists. Please enter a different one.");

                if (chartOfAccount.IsSubaccount && chartOfAccount.SubAccountId.HasValue &&
                    !await _accountingRepository.ExistsChartOfAccountByAccountIdAsync(chartOfAccount.OrganizationId, chartOfAccount.OfficeId, chartOfAccount.SubAccountId.Value))
                {
                    return BadRequest("Please select a valid parent account.");
                }

                var created = await _accountingRepository.CreateAsync(chartOfAccount);
                return Ok(new ChartOfAccountResponseDto(created));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating chart of account");
                return ServerError("The account could not be saved.");
            }
        }
        #endregion

        #region Put
        [HttpPut("chart-of-account")]
        public async Task<IActionResult> UpdateChartOfAccount([FromBody] UpdateChartOfAccountDto dto)
        {
            if (dto == null)
                return BadRequest("Account information is required.");

            var (isValid, errorMessage) = dto.IsValid(CurrentOfficeAccess);
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid chart of account request.");

            try
            {
                var existing = await _accountingRepository.GetChartOfAccountByIdAsync(CurrentOrganizationId, dto.OfficeId, dto.AccountId);
                if (existing == null)
                    return NotFound("The account could not be found. Please refresh the page and try again.");

                var chartOfAccount = dto.ToModel();
                chartOfAccount.OrganizationId = CurrentOrganizationId;

                if (await _accountingRepository.ExistsChartOfAccountByAccountNoAsync(
                    chartOfAccount.OrganizationId, chartOfAccount.OfficeId, chartOfAccount.AccountNo, chartOfAccount.AccountId))
                {
                    return BadRequest("This account number already exists. Please enter a different one.");
                }

                if (chartOfAccount.IsSubaccount && chartOfAccount.SubAccountId.HasValue &&
                    !await _accountingRepository.ExistsChartOfAccountByAccountIdAsync(chartOfAccount.OrganizationId, chartOfAccount.OfficeId, chartOfAccount.SubAccountId.Value))
                {
                    return BadRequest("Please select a valid parent account.");
                }

                var updated = await _accountingRepository.UpdateChartOfAccountByIdAsync(chartOfAccount);
                return Ok(new ChartOfAccountResponseDto(updated));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating chart of account {AccountId}", dto.AccountId);
                return ServerError("The account could not be saved.");
            }
        }
        #endregion

        #region Delete
        [HttpDelete("chart-of-account/office/{officeId:int}/accountId/{accountId:int}")]
        public async Task<IActionResult> DeleteChartOfAccountByIdAsync(int officeId, int accountId)
        {
            if (accountId < 0)
                return BadRequest("Please select a valid account.");

            try
            {
                await _accountingRepository.DeleteChartOfAccountByIdAsync(CurrentOrganizationId, officeId, accountId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting chart of account {AccountId}", accountId);
                return ServerError("The account could not be deleted.");
            }
        }
        #endregion
    }
}
