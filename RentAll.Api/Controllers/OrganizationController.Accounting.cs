using RentAll.Api.Dtos.Accounting.JournalEntries;
using RentAll.Domain.Models.Common;

namespace RentAll.Api.Controllers
{
    public partial class OrganizationController
    {
        #region Get

        [HttpGet("accounting-office")]
        public async Task<IActionResult> GetAccountingOfficesByOfficeIdAsync([FromQuery] Guid? organizationId)
        {
            try
            {
                IEnumerable<AccountingOffice> accountingOffices;
                if (IsSuperAdmin() && organizationId.HasValue && organizationId.Value != Guid.Empty)
                    accountingOffices = await _organizationRepository.GetAccountingOfficesByOrganizationIdAsync(organizationId.Value);
                else
                    accountingOffices = await _organizationRepository.GetAccountingOfficesByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
                var accountingOfficeList = accountingOffices.ToList();
                foreach (var accountingOffice in accountingOfficeList)
                {
                    accountingOffice.BankCards = await LoadBankCardsNoDecryptionAsync(accountingOffice.OfficeId);
                    accountingOffice.Banks = await _accountingRepository.GetBankAccountsByOfficeIdAsync(accountingOffice.OrganizationId, accountingOffice.OfficeId);
                }

                var response = new List<AccountingOfficeResponseDto>();
                foreach (var accountingOffice in accountingOfficeList)
                {
                    await ProtectStoredBankAccountsAsync(accountingOffice);
                    var dto = new AccountingOfficeResponseDto(accountingOffice);
                    HideBankAccountNumbers(dto);
                    if (!string.IsNullOrWhiteSpace(accountingOffice.LogoPath))
                        dto.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(accountingOffice.OrganizationId, await GetOfficeNameAsync(accountingOffice.OfficeId), accountingOffice.LogoPath, ImageType.Logos);
                    response.Add(dto);
                }
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all accounting offices");
                return ServerError("An error occurred while retrieving accounting offices");
            }
        }

        [HttpGet("accounting-office/{officeId}")]
        public async Task<IActionResult> GetAccountingOfficeByIdAsync(int officeId)
        {
            if (officeId <= 0)
                return BadRequest("Office ID is required");

            try
            {
                var accountingOffice = await LoadAccountingOfficeWithBankCardsAsync(officeId);
                if (accountingOffice == null)
                    return NotFound("Accounting office not found");

                await ProtectStoredBankAccountsAsync(accountingOffice);
                var response = new AccountingOfficeResponseDto(accountingOffice);
                HideBankAccountNumbers(response);
                if (!string.IsNullOrWhiteSpace(accountingOffice.LogoPath))
                    response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(accountingOffice.OrganizationId, await GetOfficeNameAsync(officeId), accountingOffice.LogoPath, ImageType.Logos);
                if (!string.IsNullOrWhiteSpace(accountingOffice.CheckStockPath))
                    response.CheckStockFileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(accountingOffice.OrganizationId, await GetOfficeNameAsync(officeId), accountingOffice.CheckStockPath, ImageType.CheckStocks);
                await HydrateBankAccountCheckStockAsync(response.Banks, officeId);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting accounting office by ID: {OfficeId}", officeId);
                return ServerError("An error occurred while retrieving the accounting office");
            }
        }
        #endregion

        #region Post
        [HttpPost("accounting-office")]
        public async Task<IActionResult> CreateAccountingOffice([FromBody] CreateAccountingOfficeDto dto)
        {
            if (dto == null)
                return BadRequest("Accounting office data is required");

            var organizationId = ResolveAccountingOrganizationId(dto.OrganizationId);
            var (isValid, errorMessage) = dto.IsValid(await RequiresAccountingBankInformationAsync(organizationId));
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid accounting office data");

            try
            {
                // Check if accounting office already exists
                var existing = await _organizationRepository.GetAccountingOfficeByIdAsync(organizationId, dto.OfficeId);
                if (existing != null)
                    return Conflict("Accounting office code already exists");

                var accountingOffice = dto.ToModel(CurrentUser);
                accountingOffice.OrganizationId = organizationId;

                accountingOffice.LogoPath = await _fileAttachmentHelper.SaveImageIfPresentAsync(organizationId, await GetOfficeNameAsync(dto.OfficeId), dto.FileDetails, ImageType.Logos);

                var clearBankAccount = ClearBankAccountOrNull(accountingOffice.AccountNo);
                var created = await _organizationRepository.CreateAccountingAsync(accountingOffice);
                if (clearBankAccount != null)
                {
                    created.AccountNo = clearBankAccount;
                    await ProtectAccountingOfficeBankAccountAsync(created, clearBankAccount);
                }

                var refreshedAccountingOffice = await LoadAccountingOfficeWithBankCardsAsync(created.OfficeId, organizationId);
                if (refreshedAccountingOffice == null)
                    return NotFound("Accounting office not found");

                await ProtectStoredBankAccountsAsync(refreshedAccountingOffice);
                var response = new AccountingOfficeResponseDto(refreshedAccountingOffice);
                HideBankAccountNumbers(response);
                if (!string.IsNullOrWhiteSpace(refreshedAccountingOffice.LogoPath))
                    response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(refreshedAccountingOffice.OrganizationId, await GetOfficeNameAsync(refreshedAccountingOffice.OfficeId), refreshedAccountingOffice.LogoPath, ImageType.Logos);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating accounting office");
                return ServerError("An error occurred while creating the accounting office");
            }
        }

        #endregion

        #region Put
        [HttpPut("accounting-office/{officeId}/work-order-no")]
        public async Task<IActionResult> UpdateAccountingOfficeWorkOrderNoAsync(int officeId, [FromBody] UpdateAccountingOfficeWorkOrderNoDto dto)
        {
            if (officeId <= 0)
                return BadRequest("Office ID is required");

            if (dto == null)
                return BadRequest("Work order number data is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid work order number data");

            try
            {
                var existing = await _organizationRepository.GetAccountingOfficeByIdAsync(CurrentOrganizationId, officeId);
                if (existing == null)
                    return NotFound("Accounting office not found");

                var updated = await _organizationRepository.UpdateAccountingOfficeWorkOrderNoByIdAsync(
                    CurrentOrganizationId,
                    officeId,
                    dto.WorkOrderNo,
                    CurrentUser);

                return Ok(new AccountingOfficeWorkOrderNoResponseDto(updated.OfficeId, updated.WorkOrderNo));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating accounting office work order number: {OfficeId}", officeId);
                return ServerError("An error occurred while updating the accounting office work order number");
            }
        }

        [HttpPut("accounting-office/{officeId}/check-number")]
        public async Task<IActionResult> UpdateAccountingOfficeCheckNumberAsync(int officeId, [FromBody] UpdateAccountingOfficeCheckNumberDto dto)
        {
            if (officeId <= 0)
                return BadRequest("Office ID is required");

            if (dto == null)
                return BadRequest("Check number data is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid check number data");

            try
            {
                var existing = await _organizationRepository.GetAccountingOfficeByIdAsync(CurrentOrganizationId, officeId);
                if (existing == null)
                    return NotFound("Accounting office not found");

                var updated = await _organizationRepository.UpdateAccountingOfficeCheckNumberByIdAsync(
                    CurrentOrganizationId,
                    officeId,
                    dto.CurrentCheckNumber,
                    CurrentUser);

                return Ok(new AccountingOfficeCheckNumberResponseDto(updated.OfficeId, updated.CurrentCheckNumber));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating accounting office check number: {OfficeId}", officeId);
                return ServerError("An error occurred while updating the accounting office check number");
            }
        }

        [HttpPut("accounting-office/{officeId}/check-stock")]
        public async Task<IActionResult> UpdateAccountingOfficeCheckStockAsync(int officeId, [FromBody] UpdateAccountingOfficeCheckStockDto dto)
        {
            if (officeId <= 0)
                return BadRequest("Office ID is required");

            if (dto == null)
                return BadRequest("Check stock data is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid check stock data");

            try
            {
                var existing = await _organizationRepository.GetAccountingOfficeByIdAsync(CurrentOrganizationId, officeId);
                if (existing == null)
                    return NotFound("Accounting office not found");

                var officeName = await GetOfficeNameAsync(officeId);
                var checkStockPath = await _fileAttachmentHelper.ResolveImagePathForUpdateAsync(
                    CurrentOrganizationId,
                    officeName,
                    dto.CheckStockFileDetails,
                    ImageType.CheckStocks,
                    existing.CheckStockPath,
                    dto.CheckStockPath);

                var updated = await _organizationRepository.UpdateAccountingOfficeCheckStockByIdAsync(
                    CurrentOrganizationId,
                    officeId,
                    checkStockPath,
                    CurrentUser);

                FileDetails? checkStockFileDetails = null;
                if (!string.IsNullOrWhiteSpace(updated.CheckStockPath))
                {
                    checkStockFileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(
                        updated.OrganizationId,
                        officeName,
                        updated.CheckStockPath,
                        ImageType.CheckStocks);
                }

                return Ok(new AccountingOfficeCheckStockResponseDto(updated.OfficeId, updated.CheckStockPath, checkStockFileDetails));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating accounting office check stock: {OfficeId}", officeId);
                return ServerError("An error occurred while updating the accounting office check stock");
            }
        }

        [HttpPut("accounting-office")]
        public async Task<IActionResult> UpdateAccountingOffice([FromBody] UpdateAccountingOfficeDto dto)
        {
            if (dto == null)
                return BadRequest("Accounting office data is required");

            var organizationId = ResolveAccountingOrganizationId(dto.OrganizationId);
            var (isValid, errorMessage) = dto.IsValid(await RequiresAccountingBankInformationAsync(organizationId));
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid accounting office data");

            try
            {
                // Check if accounting office exists
                var existing = await _organizationRepository.GetAccountingOfficeByIdAsync(organizationId, dto.OfficeId);
                if (existing == null)
                    return NotFound("Accounting office not found");

                var softClosedPeriodChanged = existing.SoftClosedMonth != dto.SoftClosedMonth || existing.SoftClosedYear != dto.SoftClosedYear;
                var hardClosedPeriodChanged = existing.HardClosedMonth != dto.HardClosedMonth || existing.HardClosedYear != dto.HardClosedYear;
                var hardClosedPeriodDecreased = hardClosedPeriodChanged
                    && GetAccountingOfficeClosedPeriodOrdinal(dto.HardClosedYear, dto.HardClosedMonth) < GetAccountingOfficeClosedPeriodOrdinal(existing.HardClosedYear, existing.HardClosedMonth);

                if (hardClosedPeriodDecreased && !IsSuperAdmin())
                    return Forbid();

                var accountingOffice = dto.ToModel(CurrentUser);
                accountingOffice.OrganizationId = organizationId;
                var clearBankAccount = ClearBankAccountOrNull(dto.AccountNo) ?? ClearBankAccountOrNull(existing.AccountNo);
                accountingOffice.AccountNo = clearBankAccount;
                var officeName = await GetOfficeNameAsync(dto.OfficeId);
                accountingOffice.LogoPath = await _fileAttachmentHelper.ResolveImagePathForUpdateAsync(organizationId, officeName, dto.FileDetails, ImageType.Logos, existing.LogoPath, dto.LogoPath);

                var updated = await _organizationRepository.UpdateAccountingAsync(accountingOffice);
                if (clearBankAccount != null)
                    await ProtectAccountingOfficeBankAccountAsync(updated, clearBankAccount);

                if (hardClosedPeriodDecreased)
                {
                    var reopenResult = await _accountingManager.ReopenHardClosedPostingStatusAfterClosedEndDateAsync(organizationId, updated.OfficeId, updated.HardClosedMonth, updated.HardClosedYear, CurrentUser);
                    if (reopenResult.FailedCount > 0)
                        _logger.LogError("Accounting office hard closed reopen completed with failures for office {OfficeId}: {FailedCount} failed, errors: {Errors}", updated.OfficeId, reopenResult.FailedCount, string.Join("; ", reopenResult.Errors));
                }

                if (softClosedPeriodChanged)
                {
                    var closeResult = await _accountingManager.CloseJournalEntriesThroughClosedPeriodAsync(organizationId, updated.OfficeId, updated.SoftClosedMonth, updated.SoftClosedYear, updated.StartMonth, updated.StartYear, PostingStatus.SoftClosed, CurrentUser);
                    if (closeResult.FailedCount > 0)
                        _logger.LogError("Accounting office closed-period soft close completed with failures for office {OfficeId}: {FailedCount} failed, errors: {Errors}", updated.OfficeId, closeResult.FailedCount, string.Join("; ", closeResult.Errors));
                }

                if (hardClosedPeriodChanged)
                {
                    var closeResult = await _accountingManager.CloseJournalEntriesThroughClosedPeriodAsync(organizationId, updated.OfficeId, updated.HardClosedMonth, updated.HardClosedYear, updated.StartMonth, updated.StartYear, PostingStatus.HardClosed, CurrentUser);
                    if (closeResult.FailedCount > 0)
                        _logger.LogError("Accounting office closed-period hard close completed with failures for office {OfficeId}: {FailedCount} failed, errors: {Errors}", updated.OfficeId, closeResult.FailedCount, string.Join("; ", closeResult.Errors));
                }

                var refreshedAccountingOffice = await LoadAccountingOfficeWithBankCardsAsync(updated.OfficeId, organizationId);
                if (refreshedAccountingOffice == null)
                    return NotFound("Accounting office not found");

                await ProtectStoredBankAccountsAsync(refreshedAccountingOffice);
                var response = new AccountingOfficeResponseDto(refreshedAccountingOffice);
                HideBankAccountNumbers(response);
                if (!string.IsNullOrWhiteSpace(refreshedAccountingOffice.LogoPath))
                    response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(refreshedAccountingOffice.OrganizationId, await GetOfficeNameAsync(refreshedAccountingOffice.OfficeId), refreshedAccountingOffice.LogoPath, ImageType.Logos);
                await HydrateBankAccountCheckStockAsync(response.Banks, refreshedAccountingOffice.OfficeId);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating accounting office: {OfficeId}", dto.OfficeId);
                return ServerError("An error occurred while updating the accounting office");
            }
        }

        [HttpPost("accounting-office/{officeId}/reopen-hard-closed-posting-status")]
        public async Task<IActionResult> ReopenHardClosedPostingStatusAsync(int officeId, [FromBody] ReopenHardClosedPostingStatusDto dto)
        {
            if (!IsSuperAdmin())
                return Forbid();

            if (officeId <= 0)
                return BadRequest("Office ID is required");

            if (dto == null)
                return BadRequest("Reopen request is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid reopen request");

            try
            {
                var organizationId = ResolveAccountingOrganizationId(dto.OrganizationId);
                var existing = await _organizationRepository.GetAccountingOfficeByIdAsync(organizationId, officeId);
                if (existing == null)
                    return NotFound("Accounting office not found");

                var result = await _accountingManager.ReopenHardClosedPostingStatusAfterClosedEndDateAsync(organizationId, officeId, dto.HardClosedMonth, dto.HardClosedYear, CurrentUser);

                if (result.FailedCount > 0)
                {
                    _logger.LogError(
                        "Accounting office hard closed reopen completed with failures for office {OfficeId}: {FailedCount} failed, errors: {Errors}",
                        officeId,
                        result.FailedCount,
                        string.Join("; ", result.Errors));
                }

                return Ok(new CloseAccountingPeriodResultDto(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reopening hard closed posting status: {OfficeId}", officeId);
                return ServerError("An error occurred while reopening hard closed posting status");
            }
        }

        [HttpPost("accounting-office/{officeId}/resync-posting-status")]
        public async Task<IActionResult> ResyncAccountingOfficePostingStatusAsync(int officeId, [FromBody] ResyncAccountingOfficeClosedPeriodDto dto)
        {
            if (officeId <= 0)
                return BadRequest("Office ID is required");

            if (dto == null)
                return BadRequest("Resync request is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid resync request");

            try
            {
                var organizationId = ResolveAccountingOrganizationId(dto.OrganizationId);
                var existing = await _organizationRepository.GetAccountingOfficeByIdAsync(organizationId, officeId);
                if (existing == null)
                    return NotFound("Accounting office not found");

                var result = await _accountingManager.ResyncAccountingOfficePostingStatusAsync(organizationId, officeId, dto.SoftClosedMonth, dto.SoftClosedYear, dto.HardClosedMonth, dto.HardClosedYear, dto.StartMonth, dto.StartYear, CurrentUser);

                if (result.FailedCount > 0)
                {
                    _logger.LogError(
                        "Accounting office posting status resync completed with failures for office {OfficeId}: {FailedCount} failed, errors: {Errors}",
                        officeId,
                        result.FailedCount,
                        string.Join("; ", result.Errors));
                }

                return Ok(new CloseAccountingPeriodResultDto(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resyncing accounting office posting status: {OfficeId}", officeId);
                return ServerError("An error occurred while resyncing posting status");
            }
        }

        #endregion

        #region Delete
        [HttpDelete("accounting-office/{officeId}")]
        public async Task<IActionResult> DeleteAccountingOfficeByIdAsync(int officeId)
        {
            if (officeId <= 0)
                return BadRequest("Office ID is required");

            try
            {
                // Check if accounting office exists and be sure to delete the logo file
                var office = await _organizationRepository.GetAccountingOfficeByIdAsync(CurrentOrganizationId, officeId);
                if (office != null && !string.IsNullOrWhiteSpace(office.LogoPath))
                    await _fileService.DeleteImageAsync(office.OrganizationId, await GetOfficeNameAsync(officeId), office.LogoPath, ImageType.Logos);

                await DeleteBankCardsForOfficeAsync(officeId);
                await DeleteBanksForOfficeAsync(officeId);

                await _organizationRepository.DeleteAccountingOfficeByIdAsync(CurrentOrganizationId, officeId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting accounting office: {OfficeId}", officeId);
                return ServerError("An error occurred while deleting the accounting office");
            }
        }

        #endregion

        #region Private Methods
        private async Task<List<BankCard>> LoadBankCardsNoDecryptionAsync(int officeId)
        {
            var bankCards = await _accountingRepository.GetBankCardsByOfficeIdAsync(CurrentOrganizationId, officeId);
            return bankCards;
        }

        private async Task<List<BankCard>> LoadBankCardsAsync(int officeId)
        {
            var bankCards = await _accountingRepository.GetBankCardsByOfficeIdAsync(CurrentOrganizationId, officeId);
            await DecryptAndMaskBankCardsAsync(bankCards);
            return bankCards;
        }

        private Guid ResolveAccountingOrganizationId(Guid requestedOrganizationId)
        {
            return IsSuperAdmin() && requestedOrganizationId != Guid.Empty ? requestedOrganizationId : CurrentOrganizationId;
        }

        private static int GetAccountingOfficeClosedPeriodOrdinal(int year, int month)
            => year * 12 + month;

        private async Task<bool> RequiresAccountingBankInformationAsync(Guid organizationId)
        {
            return !await IsPartnerOrganizationAsync(organizationId);
        }

        private async Task<AccountingOffice?> LoadAccountingOfficeWithBankCardsAsync(int officeId, Guid? organizationId = null)
        {
            var resolvedOrganizationId = organizationId.HasValue ? ResolveAccountingOrganizationId(organizationId.Value) : CurrentOrganizationId;
            var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(resolvedOrganizationId, officeId);
            if (accountingOffice == null)
                return null;

            accountingOffice.BankCards = await LoadBankCardsNoDecryptionAsync(officeId);
            accountingOffice.Banks = await _accountingRepository.GetBankAccountsByOfficeIdAsync(resolvedOrganizationId, officeId);
            return accountingOffice;
        }

        private async Task DeleteBanksForOfficeAsync(int officeId)
        {
            var existingBanks = await _accountingRepository.GetBankAccountsByOfficeIdAsync(CurrentOrganizationId, officeId);
            foreach (var existingBank in existingBanks)
                await DeleteStoredBankAccountAsync(existingBank);
        }

        private async Task DeleteBankCardsForOfficeAsync(int officeId)
        {
            var existingCards = await _accountingRepository.GetBankCardsByOfficeIdAsync(CurrentOrganizationId, officeId);
            foreach (var existingCard in existingCards)
                await _accountingRepository.DeleteBankCardByIdAsync(existingCard.BankCardId, CurrentOrganizationId, officeId);
        }

        private async Task DecryptAndMaskBankCardsAsync(List<BankCard> bankCards)
        {
            foreach (var bankCard in bankCards)
            {
                if (string.IsNullOrWhiteSpace(bankCard.CardNumber))
                    continue;

                var cipherBytes = Convert.FromBase64String(bankCard.CardNumber);
                bankCard.CardNumber = await _encryptionService.DecryptAsync(cipherBytes);
                bankCard.LastFour = ExtractLastFour(bankCard.CardNumber);
            }
        }

        private static string ExtractLastFour(string cardNumber)
            => string.IsNullOrWhiteSpace(cardNumber)
                ? string.Empty
                : (cardNumber.Length <= 4 ? cardNumber : cardNumber[^4..]);
        #endregion

    }
}
