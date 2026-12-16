namespace RentAll.Api.Controllers;

public partial class OrganizationController
{
    [HttpGet("accounting-office/{officeId:int}/bank-account")]
    public async Task<IActionResult> GetAccountingOfficeBankAccountAsync(int officeId)
    {
        if (officeId <= 0)
            return BadRequest("Office ID is required");
        if (!CanViewOfficeSettings(officeId))
            return OfficeSettingsDenied();

        try
        {
            var accountNumber = await _bankAccountManager.RevealAccountingOfficeBankAccountAsync(CurrentOrganizationId, officeId);
            if (accountNumber == null)
                return NotFound("Accounting office not found");

            return Ok(new BankAccountRevealResponseDto { AccountNo = accountNumber });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error decrypting accounting office bank account for office {OfficeId}", officeId);
            return ServerError("An error occurred while retrieving the bank account");
        }
    }

    [HttpGet("accounting-office/{officeId:int}/bank/{bankId:int}/account-number")]
    public async Task<IActionResult> GetBankAccountNumberAsync(int officeId, int bankId)
    {
        if (officeId <= 0)
            return BadRequest("Office ID is required");
        if (!CanViewOfficeSettings(officeId))
            return OfficeSettingsDenied();
        if (bankId <= 0)
            return BadRequest("Bank ID is required");

        try
        {
            var accountNumber = await _bankAccountManager.RevealBankAccountNumberAsync(CurrentOrganizationId, officeId, bankId);
            if (accountNumber == null)
                return NotFound("Bank not found");

            return Ok(new BankAccountRevealResponseDto { AccountNo = accountNumber });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error decrypting bank account {BankId} for office {OfficeId}", bankId, officeId);
            return ServerError("An error occurred while retrieving the bank account");
        }
    }

    private static void HideBankAccountNumbers(AccountingOfficeResponseDto response)
    {
        response.AccountNo = null;
        foreach (var bank in response.Banks)
            bank.AccountNo = null;
    }
}
