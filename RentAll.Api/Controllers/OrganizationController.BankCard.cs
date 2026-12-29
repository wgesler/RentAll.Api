using RentAll.Api.Dtos.Accounting.BankCards;

namespace RentAll.Api.Controllers
{
    public partial class OrganizationController
    {
        #region Bank Card Get
        [HttpGet("accounting-office/{officeId:int}/bank-card/{bankCardId:int}/pan")]
        public async Task<IActionResult> GetBankCardPanAsync(int officeId, int bankCardId)
        {
            if (officeId <= 0)
                return BadRequest("Office is required.");
            if (!CanViewOfficeSettings(officeId))
                return OfficeSettingsDenied();

            if (bankCardId <= 0)
                return BadRequest("Bank card is required.");

            try
            {
                var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(CurrentOrganizationId, officeId);
                if (accountingOffice == null)
                    return NotFound("The accounting office could not be found. Please refresh the page and try again.");

                var existing = await _accountingRepository.GetBankCardByIdAsync(bankCardId, CurrentOrganizationId, officeId);
                if (existing == null)
                    return NotFound("The bank card could not be found. Please refresh the page and try again.");

                var cardNumber = await _bankAccountManager.RevealBankCardNumberAsync(existing);
                return Ok(new BankCardPanResponseDto(cardNumber));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting bank card PAN {BankCardId} for office: {OfficeId}", bankCardId, officeId);
                return ServerError("The bank card number could not be loaded.");
            }
        }
        #endregion

        #region Bank Card Post
        [HttpPost("accounting-office/{officeId:int}/bank-card")]
        public async Task<IActionResult> CreateBankCardAsync(int officeId, [FromBody] CreateBankCardDto dto)
        {
            if (officeId <= 0)
                return BadRequest("Office is required.");
            if (!CanViewOfficeSettings(officeId))
                return OfficeSettingsDenied();

            if (dto == null)
                return BadRequest("Bank card information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid bank card data.");

            try
            {
                var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(CurrentOrganizationId, officeId);
                if (accountingOffice == null)
                    return NotFound("The accounting office could not be found. Please refresh the page and try again.");

                var created = await CreateBankCardInternalAsync(officeId, dto);
                return Ok(new BankCardResponseDto(created));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating bank card for office: {OfficeId}", officeId);
                return ServerError("The bank card could not be saved.");
            }
        }
        #endregion

        #region Bank Card Put
        [HttpPut("accounting-office/{officeId:int}/bank-card/{bankCardId:int}")]
        public async Task<IActionResult> UpdateBankCardAsync(int officeId, int bankCardId, [FromBody] UpdateBankCardDto dto)
        {
            if (officeId <= 0)
                return BadRequest("Office is required.");
            if (!CanViewOfficeSettings(officeId))
                return OfficeSettingsDenied();

            if (bankCardId <= 0)
                return BadRequest("Bank card is required.");

            if (dto == null)
                return BadRequest("Bank card information is required.");

            var (isValid, errorMessage) = dto.IsValid(bankCardId);
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid bank card data.");

            try
            {
                var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(CurrentOrganizationId, officeId);
                if (accountingOffice == null)
                    return NotFound("The accounting office could not be found. Please refresh the page and try again.");

                var existing = await _accountingRepository.GetBankCardByIdAsync(bankCardId, CurrentOrganizationId, officeId);
                if (existing == null)
                    return NotFound("The bank card could not be found. Please refresh the page and try again.");

                var updated = await UpdateBankCardInternalAsync(officeId, dto, existing);
                return Ok(new BankCardResponseDto(updated));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating bank card {BankCardId} for office: {OfficeId}", bankCardId, officeId);
                return ServerError("The bank card could not be saved.");
            }
        }
        #endregion

        #region Bank Card Delete
        [HttpDelete("accounting-office/{officeId:int}/bank-card/{bankCardId:int}")]
        public async Task<IActionResult> DeleteBankCardAsync(int officeId, int bankCardId)
        {
            if (officeId <= 0)
                return BadRequest("Office is required.");
            if (!CanViewOfficeSettings(officeId))
                return OfficeSettingsDenied();

            if (bankCardId <= 0)
                return BadRequest("Bank card is required.");

            try
            {
                var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(CurrentOrganizationId, officeId);
                if (accountingOffice == null)
                    return NotFound("The accounting office could not be found. Please refresh the page and try again.");

                var existing = await _accountingRepository.GetBankCardByIdAsync(bankCardId, CurrentOrganizationId, officeId);
                if (existing == null)
                    return NotFound("The bank card could not be found. Please refresh the page and try again.");

                await _accountingRepository.DeleteBankCardByIdAsync(bankCardId, CurrentOrganizationId, officeId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting bank card {BankCardId} for office: {OfficeId}", bankCardId, officeId);
                return ServerError("The bank card could not be deleted.");
            }
        }
        #endregion

        #region Bank Card Private Methods
        private Task<BankCard> CreateBankCardInternalAsync(int officeId, CreateBankCardDto dto)
            => _bankAccountManager.CreateBankCardAsync(dto.ToModel(CurrentOrganizationId, officeId));

        private Task<BankCard> UpdateBankCardInternalAsync(int officeId, UpdateBankCardDto dto, BankCard existing)
            => _bankAccountManager.UpdateBankCardAsync(dto.ToModel(CurrentOrganizationId, officeId), existing);
        #endregion
    }
}
