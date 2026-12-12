using RentAll.Domain.Enums;
using RentAll.Domain.Helpers;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Models;

namespace RentAll.Domain.Managers;

/// <summary>
/// An office's bank accounts and bank cards. Account numbers are stored encrypted with only the last four in clear;
/// card numbers are stored encrypted. Anything still saved in clear is encrypted the next time it is loaded.
/// </summary>
public class BankAccountManager : IBankAccountManager
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IAccountingRepository _accountingRepository;
    private readonly IEncryptionService _encryptionService;
    private readonly IFileService _fileService;

    public BankAccountManager(IOrganizationRepository organizationRepository, IAccountingRepository accountingRepository, IEncryptionService encryptionService, IFileService fileService)
    {
        _organizationRepository = organizationRepository;
        _accountingRepository = accountingRepository;
        _encryptionService = encryptionService;
        _fileService = fileService;
    }

    #region Bank Account Numbers
    /// <summary>Encrypts the office's account number and its banks' account numbers if any are still stored in clear.</summary>
    public async Task ProtectStoredBankAccountsAsync(AccountingOffice office, Guid currentUser)
    {
        if (BankAccountNumber.IsClear(office.AccountNo))
            await ProtectAccountingOfficeBankAccountAsync(office, office.AccountNo!, currentUser);

        foreach (var bank in office.Banks)
        {
            if (BankAccountNumber.IsClear(bank.AccountNo))
                await ProtectBankAccountNumberAsync(bank, bank.AccountNo!, currentUser);
        }
    }

    public async Task ProtectAccountingOfficeBankAccountAsync(AccountingOffice office, string clearValue, Guid currentUser)
    {
        var digits = BankAccountNumber.DigitsOnly(clearValue);
        var lastFour = digits.Length <= 4 ? digits : digits[^4..];
        var encrypted = await _encryptionService.EncryptAsync(digits);
        await _organizationRepository.SaveEncryptedAccountingOfficeBankAccountAsync(office.OrganizationId, office.OfficeId, encrypted, lastFour, currentUser);
        office.AccountNo = null;
        office.AccountNoLastFour = lastFour;
    }

    public async Task ProtectBankAccountNumberAsync(BankAccount bank, string clearValue, Guid currentUser)
    {
        var digits = BankAccountNumber.DigitsOnly(clearValue);
        var lastFour = digits.Length <= 4 ? digits : digits[^4..];
        var encrypted = await _encryptionService.EncryptAsync(digits);
        await _accountingRepository.SaveEncryptedBankAccountAsync(bank.BankAccountId, bank.OrganizationId, bank.OfficeId, encrypted, lastFour, currentUser);
        bank.AccountNo = null;
        bank.AccountNoLastFour = lastFour;
    }

    /// <summary>The office's full account number; empty when none is saved, null when the accounting office isn't found.</summary>
    public async Task<string?> RevealAccountingOfficeBankAccountAsync(Guid organizationId, int officeId)
    {
        var office = await _organizationRepository.GetAccountingOfficeByIdAsync(organizationId, officeId);
        if (office == null)
            return null;

        if (BankAccountNumber.IsClear(office.AccountNo))
            return BankAccountNumber.DigitsOnly(office.AccountNo!);

        var encrypted = await _organizationRepository.GetEncryptedAccountingOfficeBankAccountAsync(organizationId, officeId);
        if (encrypted == null || encrypted.Length == 0)
            return string.Empty;

        return await _encryptionService.DecryptAsync(encrypted);
    }

    /// <summary>A bank's full account number; empty when none is saved, null when the bank isn't found.</summary>
    public async Task<string?> RevealBankAccountNumberAsync(Guid organizationId, int officeId, int bankId)
    {
        var bank = await _accountingRepository.GetBankAccountByIdAsync(bankId, organizationId, officeId);
        if (bank == null)
            return null;

        if (BankAccountNumber.IsClear(bank.AccountNo))
            return BankAccountNumber.DigitsOnly(bank.AccountNo!);

        var encrypted = await _accountingRepository.GetEncryptedBankAccountAsync(bankId, organizationId, officeId);
        if (encrypted == null || encrypted.Length == 0)
            return string.Empty;

        return await _encryptionService.DecryptAsync(encrypted);
    }

    /// <summary>Deletes the bank's check stock file (if any), then the bank.</summary>
    public async Task DeleteBankAccountAsync(BankAccount bank)
    {
        if (!string.IsNullOrWhiteSpace(bank.CheckStockPath))
        {
            var office = await _organizationRepository.GetOfficeByIdAsync(bank.OfficeId, bank.OrganizationId);
            await _fileService.DeleteImageAsync(bank.OrganizationId, office?.Name, bank.CheckStockPath, ImageType.CheckStocks);
        }

        await _accountingRepository.DeleteBankAccountByIdAsync(bank.BankAccountId, bank.OrganizationId, bank.OfficeId);
    }
    #endregion

    #region Bank Cards
    /// <summary>Decrypts each card's number in place and sets its last four.</summary>
    public async Task DecryptBankCardsAsync(List<BankCard> bankCards)
    {
        foreach (var bankCard in bankCards)
        {
            if (string.IsNullOrWhiteSpace(bankCard.CardNumber))
                continue;

            var cipherBytes = Convert.FromBase64String(bankCard.CardNumber);
            bankCard.CardNumber = await _encryptionService.DecryptAsync(cipherBytes);
            bankCard.LastFour = BankAccountNumber.LastFour(bankCard.CardNumber);
        }
    }

    /// <summary>The card's full number; empty when none is saved.</summary>
    public async Task<string> RevealBankCardNumberAsync(BankCard bankCard)
    {
        if (string.IsNullOrWhiteSpace(bankCard.CardNumber))
            return string.Empty;

        var cipherBytes = Convert.FromBase64String(bankCard.CardNumber);
        return await _encryptionService.DecryptAsync(cipherBytes);
    }

    public async Task<BankCard> CreateBankCardAsync(BankCard bankCard)
    {
        bankCard.LastFour = BankAccountNumber.LastFour(bankCard.CardNumber);
        var encrypted = await _encryptionService.EncryptAsync(bankCard.CardNumber);
        return await _accountingRepository.CreateAsync(bankCard, encrypted);
    }

    /// <summary>Without a new card number the saved (encrypted) number and last four are kept.</summary>
    public async Task<BankCard> UpdateBankCardAsync(BankCard bankCard, BankCard existing)
    {
        byte[] encrypted;
        if (string.IsNullOrWhiteSpace(bankCard.CardNumber))
        {
            encrypted = Convert.FromBase64String(existing.CardNumber);
            bankCard.LastFour = existing.LastFour;
        }
        else
        {
            bankCard.LastFour = BankAccountNumber.LastFour(bankCard.CardNumber);
            encrypted = await _encryptionService.EncryptAsync(bankCard.CardNumber);
        }

        return await _accountingRepository.UpdateByIdAsync(bankCard, encrypted);
    }
    #endregion

    #region Office Delete
    /// <summary>When an accounting office is deleted: its bank cards, then its banks (with their check stock files).</summary>
    public async Task DeleteOfficeBanksAndCardsAsync(Guid organizationId, int officeId)
    {
        var existingCards = await _accountingRepository.GetBankCardsByOfficeIdAsync(organizationId, officeId);
        foreach (var existingCard in existingCards)
            await _accountingRepository.DeleteBankCardByIdAsync(existingCard.BankCardId, organizationId, officeId);

        var existingBanks = await _accountingRepository.GetBankAccountsByOfficeIdAsync(organizationId, officeId);
        foreach (var existingBank in existingBanks)
            await DeleteBankAccountAsync(existingBank);
    }
    #endregion
}
