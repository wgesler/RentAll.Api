using Moq;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;

namespace RentAll.Test;

/// <summary>
/// BankAccountManager: office bank accounts and bank cards (moved out of OrganizationController).
/// </summary>
public class BankAccountManagerTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid CurrentUser = Guid.NewGuid();
    private const int OfficeId = 4;
    private static readonly byte[] Cipher = { 1, 2, 3 };
    private const string CipherBase64 = "AQID";

    private readonly Mock<IOrganizationRepository> _organizationRepository = new();
    private readonly Mock<IAccountingRepository> _accountingRepository = new();
    private readonly Mock<IEncryptionService> _encryptionService = new();
    private readonly Mock<IFileService> _fileService = new();

    public BankAccountManagerTests()
    {
        _encryptionService.Setup(s => s.EncryptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(Cipher);
        _encryptionService.Setup(s => s.DecryptAsync(It.Is<byte[]>(b => b.SequenceEqual(Cipher)), It.IsAny<CancellationToken>())).ReturnsAsync("123456789");
    }

    #region Bank Account Numbers

    [Fact]
    public async Task ProtectStoredBankAccounts_EncryptsOnlyClearNumbers()
    {
        var clearBank = new BankAccount { BankAccountId = 2, OrganizationId = OrganizationId, OfficeId = OfficeId, AccountNo = "987654321" };
        var maskedBank = new BankAccount { BankAccountId = 3, OrganizationId = OrganizationId, OfficeId = OfficeId, AccountNo = "****1111", AccountNoLastFour = "1111" };
        var office = new AccountingOffice { OrganizationId = OrganizationId, OfficeId = OfficeId, AccountNo = "1234-5678-9012", Banks = new List<BankAccount> { clearBank, maskedBank } };

        await CreateManager().ProtectStoredBankAccountsAsync(office, CurrentUser);

        _encryptionService.Verify(s => s.EncryptAsync("123456789012", It.IsAny<CancellationToken>()), Times.Once);
        _organizationRepository.Verify(r => r.SaveEncryptedAccountingOfficeBankAccountAsync(OrganizationId, OfficeId, Cipher, "9012", CurrentUser), Times.Once);
        Assert.Null(office.AccountNo);
        Assert.Equal("9012", office.AccountNoLastFour);

        _accountingRepository.Verify(r => r.SaveEncryptedBankAccountAsync(2, OrganizationId, OfficeId, Cipher, "4321", CurrentUser), Times.Once);
        Assert.Null(clearBank.AccountNo);
        Assert.Equal("4321", clearBank.AccountNoLastFour);

        _accountingRepository.Verify(r => r.SaveEncryptedBankAccountAsync(3, It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<Guid>()), Times.Never);
        Assert.Equal("****1111", maskedBank.AccountNo);
    }

    [Fact]
    public async Task RevealAccountingOfficeBankAccount_Cases()
    {
        var manager = CreateManager();

        Assert.Null(await manager.RevealAccountingOfficeBankAccountAsync(OrganizationId, OfficeId));

        _organizationRepository.Setup(r => r.GetAccountingOfficeByIdAsync(OrganizationId, OfficeId)).ReturnsAsync(new AccountingOffice { AccountNo = "12-34 56" });
        Assert.Equal("123456", await manager.RevealAccountingOfficeBankAccountAsync(OrganizationId, OfficeId));

        _organizationRepository.Setup(r => r.GetAccountingOfficeByIdAsync(OrganizationId, OfficeId)).ReturnsAsync(new AccountingOffice { AccountNo = null });
        Assert.Equal(string.Empty, await manager.RevealAccountingOfficeBankAccountAsync(OrganizationId, OfficeId));

        _organizationRepository.Setup(r => r.GetEncryptedAccountingOfficeBankAccountAsync(OrganizationId, OfficeId)).ReturnsAsync(Cipher);
        Assert.Equal("123456789", await manager.RevealAccountingOfficeBankAccountAsync(OrganizationId, OfficeId));
    }

    [Fact]
    public async Task RevealBankAccountNumber_Cases()
    {
        var manager = CreateManager();

        Assert.Null(await manager.RevealBankAccountNumberAsync(OrganizationId, OfficeId, 7));

        _accountingRepository.Setup(r => r.GetBankAccountByIdAsync(7, OrganizationId, OfficeId)).ReturnsAsync(new BankAccount { BankAccountId = 7, AccountNo = "11112222" });
        Assert.Equal("11112222", await manager.RevealBankAccountNumberAsync(OrganizationId, OfficeId, 7));

        _accountingRepository.Setup(r => r.GetBankAccountByIdAsync(7, OrganizationId, OfficeId)).ReturnsAsync(new BankAccount { BankAccountId = 7, AccountNo = "****2222" });
        Assert.Equal(string.Empty, await manager.RevealBankAccountNumberAsync(OrganizationId, OfficeId, 7));

        _accountingRepository.Setup(r => r.GetEncryptedBankAccountAsync(7, OrganizationId, OfficeId)).ReturnsAsync(Cipher);
        Assert.Equal("123456789", await manager.RevealBankAccountNumberAsync(OrganizationId, OfficeId, 7));
    }

    [Fact]
    public async Task DeleteBankAccount_DeletesCheckStockFileFirst()
    {
        _organizationRepository.Setup(r => r.GetOfficeByIdAsync(OfficeId, OrganizationId)).ReturnsAsync(new Office { OfficeId = OfficeId, Name = "Denver" });
        var bank = new BankAccount { BankAccountId = 7, OrganizationId = OrganizationId, OfficeId = OfficeId, CheckStockPath = "org/Denver/checkstocks/a.png" };

        await CreateManager().DeleteBankAccountAsync(bank);

        _fileService.Verify(f => f.DeleteImageAsync(OrganizationId, "Denver", "org/Denver/checkstocks/a.png", ImageType.CheckStocks), Times.Once);
        _accountingRepository.Verify(r => r.DeleteBankAccountByIdAsync(7, OrganizationId, OfficeId), Times.Once);
    }

    [Fact]
    public async Task DeleteBankAccount_WithoutCheckStockSkipsFile()
    {
        var bank = new BankAccount { BankAccountId = 7, OrganizationId = OrganizationId, OfficeId = OfficeId, CheckStockPath = null };

        await CreateManager().DeleteBankAccountAsync(bank);

        _fileService.Verify(f => f.DeleteImageAsync(It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<ImageType>()), Times.Never);
        _accountingRepository.Verify(r => r.DeleteBankAccountByIdAsync(7, OrganizationId, OfficeId), Times.Once);
    }

    #endregion

    #region Bank Cards

    [Fact]
    public async Task CreateBankCard_SetsLastFourAndEncrypts()
    {
        var card = new BankCard { CardNumber = "4111111111114242" };

        await CreateManager().CreateBankCardAsync(card);

        Assert.Equal("4242", card.LastFour);
        _encryptionService.Verify(s => s.EncryptAsync("4111111111114242", It.IsAny<CancellationToken>()), Times.Once);
        _accountingRepository.Verify(r => r.CreateAsync(card, Cipher), Times.Once);
    }

    [Fact]
    public async Task UpdateBankCard_WithoutNewNumberKeepsSavedNumber()
    {
        var card = new BankCard { BankCardId = 5, CardNumber = string.Empty };
        var existing = new BankCard { BankCardId = 5, CardNumber = CipherBase64, LastFour = "9999" };

        await CreateManager().UpdateBankCardAsync(card, existing);

        Assert.Equal("9999", card.LastFour);
        _encryptionService.Verify(s => s.EncryptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _accountingRepository.Verify(r => r.UpdateByIdAsync(card, It.Is<byte[]>(b => b.SequenceEqual(Cipher))), Times.Once);
    }

    [Fact]
    public async Task UpdateBankCard_WithNewNumberEncryptsIt()
    {
        var card = new BankCard { BankCardId = 5, CardNumber = "5555444433331111" };
        var existing = new BankCard { BankCardId = 5, CardNumber = CipherBase64, LastFour = "9999" };

        await CreateManager().UpdateBankCardAsync(card, existing);

        Assert.Equal("1111", card.LastFour);
        _encryptionService.Verify(s => s.EncryptAsync("5555444433331111", It.IsAny<CancellationToken>()), Times.Once);
        _accountingRepository.Verify(r => r.UpdateByIdAsync(card, Cipher), Times.Once);
    }

    [Fact]
    public async Task RevealBankCardNumber_BlankIsEmptyOtherwiseDecrypted()
    {
        var manager = CreateManager();

        Assert.Equal(string.Empty, await manager.RevealBankCardNumberAsync(new BankCard { CardNumber = "" }));
        Assert.Equal("123456789", await manager.RevealBankCardNumberAsync(new BankCard { CardNumber = CipherBase64 }));
    }

    [Fact]
    public async Task DecryptBankCards_DecryptsInPlaceAndSkipsBlank()
    {
        var encrypted = new BankCard { CardNumber = CipherBase64 };
        var blank = new BankCard { CardNumber = "" };

        await CreateManager().DecryptBankCardsAsync(new List<BankCard> { encrypted, blank });

        Assert.Equal("123456789", encrypted.CardNumber);
        Assert.Equal("6789", encrypted.LastFour);
        Assert.Equal(string.Empty, blank.CardNumber);
    }

    [Fact]
    public async Task DeleteOfficeBanksAndCards_DeletesCardsThenBanks()
    {
        _accountingRepository.Setup(r => r.GetBankCardsByOfficeIdAsync(OrganizationId, OfficeId)).ReturnsAsync(new List<BankCard> { new() { BankCardId = 11 }, new() { BankCardId = 12 } });
        _accountingRepository.Setup(r => r.GetBankAccountsByOfficeIdAsync(OrganizationId, OfficeId)).ReturnsAsync(new List<BankAccount> { new() { BankAccountId = 21, OrganizationId = OrganizationId, OfficeId = OfficeId } });

        await CreateManager().DeleteOfficeBanksAndCardsAsync(OrganizationId, OfficeId);

        _accountingRepository.Verify(r => r.DeleteBankCardByIdAsync(11, OrganizationId, OfficeId), Times.Once);
        _accountingRepository.Verify(r => r.DeleteBankCardByIdAsync(12, OrganizationId, OfficeId), Times.Once);
        _accountingRepository.Verify(r => r.DeleteBankAccountByIdAsync(21, OrganizationId, OfficeId), Times.Once);
    }

    #endregion

    #region Private Helpers

    private BankAccountManager CreateManager()
    {
        return new BankAccountManager(_organizationRepository.Object, _accountingRepository.Object, _encryptionService.Object, _fileService.Object);
    }

    #endregion
}
