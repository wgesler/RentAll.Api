using RentAll.Domain.Models;

namespace RentAll.Domain.Interfaces.Managers;

public interface IBankAccountManager
{
    Task ProtectStoredBankAccountsAsync(AccountingOffice office, Guid currentUser);
    Task ProtectAccountingOfficeBankAccountAsync(AccountingOffice office, string clearValue, Guid currentUser);
    Task ProtectBankAccountNumberAsync(BankAccount bank, string clearValue, Guid currentUser);
    Task<string?> RevealAccountingOfficeBankAccountAsync(Guid organizationId, int officeId);
    Task<string?> RevealBankAccountNumberAsync(Guid organizationId, int officeId, int bankId);
    Task DeleteBankAccountAsync(BankAccount bank);
    Task DecryptBankCardsAsync(List<BankCard> bankCards);
    Task<string> RevealBankCardNumberAsync(BankCard bankCard);
    Task<BankCard> CreateBankCardAsync(BankCard bankCard);
    Task<BankCard> UpdateBankCardAsync(BankCard bankCard, BankCard existing);
    Task DeleteOfficeBanksAndCardsAsync(Guid organizationId, int officeId);
}
