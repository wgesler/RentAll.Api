using RentAll.Api.Dtos.Contacts;
using RentAll.Domain.Helpers;

namespace RentAll.Api.Controllers;

public partial class ContactController
{
    [HttpPost("account-numbers/encrypt-stored")]
    public async Task<IActionResult> EncryptStoredAccountNumbersAsync([FromBody] EncryptStoredAccountNumbersRequestDto? dto)
    {
        if (dto == null)
            return BadRequest("Organization ID is required");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Organization ID is required");

        if (!CanViewStoredAccountNumber())
            return Forbid();

        if (!IsSuperAdmin() && dto.OrganizationId != CurrentOrganizationId)
            return Unauthorized("You are not authorized to encrypt account numbers for this organization.");

        try
        {
            var converted = 0;
            var agreementRows = await _propertyRepository.GetClearAgreementAccountNumbersAsync(dto.OrganizationId);
            foreach (var row in agreementRows)
            {
                if (!BankAccountNumber.IsClear(row.AccountNumber))
                    continue;

                var digits = new string(row.AccountNumber.Where(char.IsDigit).ToArray());
                var lastFour = digits.Length <= 4 ? digits : digits[^4..];
                var encrypted = await _encryptionService.EncryptAsync(digits);
                await _propertyRepository.SaveEncryptedAgreementAccountNumberAsync(row.PropertyId, encrypted, lastFour);
                converted++;
            }

            return Ok(new EncryptStoredAccountNumbersResponseDto { Converted = converted });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error encrypting stored account numbers for organization {OrganizationId}", dto.OrganizationId);
            return ServerError("An error occurred while encrypting stored account numbers");
        }
    }

    [HttpDelete("{contactId:guid}/bank-information")]
    public async Task<IActionResult> ClearBankInformationAsync(Guid contactId)
    {
        if (contactId == Guid.Empty)
            return BadRequest("Contact ID is required");

        if (!CanViewStoredAccountNumber())
            return Forbid();

        try
        {
            var contact = await GetAuthorizedContactAsync(contactId);
            if (contact == null)
                return NotFound("Contact not found");

            await _contactManager.DeleteContactBankAsync(contact, CurrentUser);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error clearing bank information for contact {ContactId}", contactId);
            return ServerError("An error occurred while clearing the bank information");
        }
    }

    [HttpGet("{contactId:guid}/account-number")]
    public async Task<IActionResult> GetAccountNumberAsync(Guid contactId)
    {
        if (contactId == Guid.Empty)
            return BadRequest("Contact ID is required");

        if (!CanViewStoredAccountNumber())
            return Forbid();

        try
        {
            var contact = await GetAuthorizedContactAsync(contactId);
            if (contact == null)
                return NotFound("Contact not found");

            var accountNumber = await _contactManager.RevealAccountNumberAsync(contact);
            return Ok(new AccountNumberRevealResponseDto { AccountNumber = accountNumber });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error decrypting account number for contact {ContactId}", contactId);
            return ServerError("An error occurred while retrieving the account number");
        }
    }

    private bool CanViewStoredAccountNumber()
        => HasAnyUserGroup(
            RoleType.SuperAdmin,
            RoleType.Admin,
            RoleType.OfficeAdmin,
            RoleType.Accounting,
            RoleType.AccountingAdmin);
}
