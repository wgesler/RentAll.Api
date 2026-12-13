using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;

namespace RentAll.Test;

/// <summary>
/// ContactManager contact bank accounts: save, sync, delete, reveal, and bank details from external intakes.
/// </summary>
public class ContactManagerBankTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid CurrentUser = Guid.NewGuid();
    private const int OfficeId = 2;
    private static readonly byte[] Cipher = { 1, 2, 3 };
    private const string CipherBase64 = "AQID";

    private readonly Mock<IContactRepository> _contactRepository = new();
    private readonly Mock<IEncryptionService> _encryptionService = new();
    private ContactBank? _createdBank;
    private byte[]? _createdBankCipher;

    public ContactManagerBankTests()
    {
        _encryptionService.Setup(s => s.EncryptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(Cipher);
        _encryptionService.Setup(s => s.DecryptAsync(It.Is<byte[]>(b => b.SequenceEqual(Cipher)), It.IsAny<CancellationToken>())).ReturnsAsync("123456789");
        _contactRepository.Setup(r => r.CreateContactBankAsync(It.IsAny<ContactBank>(), It.IsAny<byte[]?>())).ReturnsAsync((ContactBank bank, byte[]? cipher) => { _createdBank = bank; _createdBankCipher = cipher; bank.ContactBankId = 5; return bank; });
        _contactRepository.Setup(r => r.UpdateContactBankByIdAsync(It.IsAny<ContactBank>(), It.IsAny<byte[]?>())).ReturnsAsync((ContactBank bank, byte[]? cipher) => bank);
    }

    [Theory]
    [InlineData("123456789", "123456789")]
    [InlineData("1234 5678-90", "1234567890")]
    [InlineData("****6789", null)]
    [InlineData("12a456", null)]
    [InlineData("123", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void ClearAccountDigits(string? input, string? expected)
    {
        Assert.Equal(expected, ContactManager.ClearAccountDigits(input));
    }

    [Fact]
    public async Task UpsertNewBank_EncryptsAndSetsLastFour()
    {
        var model = new ContactBank { BankName = "First Bank", RoutingNumber = "021000021" };

        var saved = await CreateManager().UpsertContactBankAsync(OrganizationId, OfficeId, null, model, "123456789");

        Assert.Equal(5, saved.ContactBankId);
        Assert.Equal(OrganizationId, model.OrganizationId);
        Assert.Equal(OfficeId, model.OfficeId);
        Assert.Equal("6789", model.LastFour);
        Assert.Same(Cipher, _createdBankCipher);
    }

    [Fact]
    public async Task UpsertExistingBank_MaskedNumberKeepsStoredNumberAndConsent()
    {
        var authorizedOn = DateTimeOffset.UtcNow.AddDays(-3);
        var reservationId = Guid.NewGuid();
        _contactRepository.Setup(r => r.GetContactBankByIdAsync(8, OrganizationId, OfficeId)).ReturnsAsync(new ContactBank { ContactBankId = 8, RoutingNumber = "021000021", AccountNumber = CipherBase64, LastFour = "6789", NumberConsentId = 77, ReservationId = reservationId, AuthorizedOn = authorizedOn });
        var model = new ContactBank { RoutingNumber = "021000021", BankName = "Renamed Bank" };

        await CreateManager().UpsertContactBankAsync(OrganizationId, OfficeId, 8, model, "****6789");

        Assert.Equal(8, model.ContactBankId);
        Assert.Equal("6789", model.LastFour);
        Assert.Equal(77, model.NumberConsentId);
        Assert.Equal(reservationId, model.ReservationId);
        Assert.Equal(authorizedOn, model.AuthorizedOn);
        _encryptionService.Verify(s => s.EncryptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _contactRepository.Verify(r => r.UpdateContactBankByIdAsync(model, It.Is<byte[]?>(b => b != null && b.SequenceEqual(Cipher))), Times.Once);
    }

    [Fact]
    public async Task UpsertExistingBank_NewRoutingDropsConsent()
    {
        _contactRepository.Setup(r => r.GetContactBankByIdAsync(8, OrganizationId, OfficeId)).ReturnsAsync(new ContactBank { ContactBankId = 8, RoutingNumber = "021000021", AccountNumber = CipherBase64, LastFour = "6789", NumberConsentId = 77 });
        var model = new ContactBank { RoutingNumber = "111000025" };

        await CreateManager().UpsertContactBankAsync(OrganizationId, OfficeId, 8, model, null);

        Assert.Null(model.NumberConsentId);
    }

    [Fact]
    public async Task SyncContactBank_NoBankSentKeepsExisting()
    {
        var manager = CreateManager();

        Assert.Equal(8, await manager.SyncContactBankAsync(OrganizationId, OfficeId, 8, null, null));
        Assert.Null(await manager.SyncContactBankAsync(OrganizationId, OfficeId, 0, null, null));
    }

    [Fact]
    public async Task SyncContactBank_BlankDetailsDeleteIt()
    {
        var result = await CreateManager().SyncContactBankAsync(OrganizationId, OfficeId, 8, new ContactBank(), "  ");

        Assert.Null(result);
        _contactRepository.Verify(r => r.DeleteContactBankByIdAsync(8, OrganizationId, OfficeId), Times.Once);
    }

    [Fact]
    public async Task SyncContactBank_DetailsCreateBank()
    {
        var result = await CreateManager().SyncContactBankAsync(OrganizationId, OfficeId, null, new ContactBank { BankName = "First Bank" }, "123456789");

        Assert.Equal(5, result);
    }

    [Fact]
    public async Task SaveContactBank_LinksNewBankToContact()
    {
        var contact = new Contact { ContactId = Guid.NewGuid(), OrganizationId = OrganizationId, OfficeId = OfficeId, ContactBankId = null };

        await CreateManager().SaveContactBankAsync(contact, new ContactBank { BankName = "First Bank" }, "123456789", CurrentUser);

        Assert.Equal(5, contact.ContactBankId);
        Assert.Equal(CurrentUser, contact.ModifiedBy);
        _contactRepository.Verify(r => r.UpdateByIdAsync(contact), Times.Once);
    }

    [Fact]
    public async Task DeleteContactBank_ClearsLink()
    {
        var contact = new Contact { ContactId = Guid.NewGuid(), OrganizationId = OrganizationId, OfficeId = OfficeId, ContactBankId = 8 };

        await CreateManager().DeleteContactBankAsync(contact, CurrentUser);

        _contactRepository.Verify(r => r.DeleteContactBankByIdAsync(8, OrganizationId, OfficeId), Times.Once);
        Assert.Null(contact.ContactBankId);
        _contactRepository.Verify(r => r.UpdateByIdAsync(contact), Times.Once);
    }

    [Fact]
    public async Task DeleteContactBank_NoBankDoesNothing()
    {
        await CreateManager().DeleteContactBankAsync(new Contact { ContactBankId = null }, CurrentUser);

        _contactRepository.Verify(r => r.DeleteContactBankByIdAsync(It.IsAny<int>(), It.IsAny<Guid>(), It.IsAny<int>()), Times.Never);
        _contactRepository.Verify(r => r.UpdateByIdAsync(It.IsAny<Contact>()), Times.Never);
    }

    [Fact]
    public async Task RevealAccountNumber()
    {
        var manager = CreateManager();
        var contact = new Contact { OrganizationId = OrganizationId, OfficeId = OfficeId, ContactBankId = 8 };

        Assert.Equal(string.Empty, await manager.RevealAccountNumberAsync(new Contact { ContactBankId = null }));
        Assert.Equal(string.Empty, await manager.RevealAccountNumberAsync(contact));

        _contactRepository.Setup(r => r.GetContactBankByIdAsync(8, OrganizationId, OfficeId)).ReturnsAsync(new ContactBank { ContactBankId = 8, AccountNumber = CipherBase64 });
        Assert.Equal("123456789", await manager.RevealAccountNumberAsync(contact));
    }

    [Fact]
    public async Task ApplyExternalContactBank_NothingSentChangesNothing()
    {
        var contact = new Contact { OrganizationId = OrganizationId, OfficeId = OfficeId };

        await CreateManager().ApplyExternalContactBankAsync(contact, " ", null, "****1234", null, "", CurrentUser);

        _contactRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ApplyExternalContactBank_NewBankGetsDefaults()
    {
        var contact = new Contact { ContactId = Guid.NewGuid(), OrganizationId = OrganizationId, OfficeId = OfficeId, FirstName = " Jane ", LastName = "Doe" };

        await CreateManager().ApplyExternalContactBankAsync(contact, " First Bank ", "021000021", "123456789", null, null, CurrentUser);

        Assert.NotNull(_createdBank);
        Assert.Equal("First Bank", _createdBank!.BankName);
        Assert.Equal("021000021", _createdBank.RoutingNumber);
        Assert.Equal((int)BankAccountType.PersonalChecking, _createdBank.BankAccountTypeId);
        Assert.Equal("Jane Doe", _createdBank.NameOnAccount);
        Assert.Equal("6789", _createdBank.LastFour);
        Assert.Equal(5, contact.ContactBankId);
    }

    #region Private Helpers

    private ContactManager CreateManager()
    {
        return new ContactManager(_contactRepository.Object, null!, null!, null!, null!, _encryptionService.Object, null!, NullLogger<ContactManager>.Instance);
    }

    #endregion
}
