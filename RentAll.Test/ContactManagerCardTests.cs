using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;

namespace RentAll.Test;

/// <summary>
/// ContactManager contact cards: create/update (encrypted or held by Number), sync from a contact save, defaults and Number cards.
/// </summary>
public class ContactManagerCardTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid CurrentUser = Guid.NewGuid();
    private const int OfficeId = 2;
    private static readonly byte[] Cipher = { 1, 2, 3 };
    private const string CipherBase64 = "AQID";

    private readonly Mock<IContactRepository> _contactRepository = new();
    private readonly Mock<IOrganizationRepository> _organizationRepository = new();
    private readonly Mock<IEncryptionService> _encryptionService = new();

    public ContactManagerCardTests()
    {
        _encryptionService.Setup(s => s.EncryptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(Cipher);
        _contactRepository.Setup(r => r.CreateContactCardAsync(It.IsAny<ContactCard>(), It.IsAny<byte[]?>())).ReturnsAsync((ContactCard card, byte[]? cipher) => { card.ContactCardId = 31; return card; });
        _contactRepository.Setup(r => r.UpdateContactCardByIdAsync(It.IsAny<ContactCard>(), It.IsAny<byte[]?>())).ReturnsAsync((ContactCard card, byte[]? cipher) => card);
    }

    [Theory]
    [InlineData("4111 1111 1111 4242", "4242")]
    [InlineData("123", "123")]
    [InlineData(null, "")]
    public void ExtractLastFour(string? cardNumber, string expected)
    {
        Assert.Equal(expected, ContactManager.ExtractLastFour(cardNumber));
    }

    [Fact]
    public async Task CreateCard_EncryptsWhenOfficeDoesNotUseNumber()
    {
        var model = new ContactCard { OrganizationId = OrganizationId, OfficeId = OfficeId, NumberConsentId = 5, ExpirationDate = "12/30" };

        await CreateManager().CreateContactCardAsync(model, "4111111111114242");

        Assert.Equal("4242", model.LastFour);
        Assert.False(model.IsExternallyStored);
        Assert.Null(model.NumberConsentId);
        Assert.Null(model.ExpirationDate);
        _contactRepository.Verify(r => r.CreateContactCardAsync(model, Cipher), Times.Once);
    }

    [Fact]
    public async Task CreateCard_HeldByNumberIsNotEncrypted()
    {
        UseNumberIntegration();
        var model = new ContactCard { OrganizationId = OrganizationId, OfficeId = OfficeId };

        await CreateManager().CreateContactCardAsync(model, "4111111111114242");

        Assert.True(model.IsExternallyStored);
        _encryptionService.Verify(s => s.EncryptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _contactRepository.Verify(r => r.CreateContactCardAsync(model, It.Is<byte[]?>(b => b == null)), Times.Once);
    }

    [Fact]
    public async Task UpdateCard_MaskedNumberKeepsExistingCard()
    {
        var model = new ContactCard { ContactCardId = 31, OrganizationId = OrganizationId, OfficeId = OfficeId };
        var existing = new ContactCard { ContactCardId = 31, CardNumber = CipherBase64, LastFour = "4242", ExpirationDate = "12/30", NumberConsentId = 9 };

        await CreateManager().UpdateContactCardAsync(model, "****4242", existing);

        Assert.Equal("4242", model.LastFour);
        Assert.Equal("12/30", model.ExpirationDate);
        Assert.Equal(9, model.NumberConsentId);
        _contactRepository.Verify(r => r.UpdateContactCardByIdAsync(model, It.Is<byte[]?>(b => b != null && b.SequenceEqual(Cipher))), Times.Once);
    }

    [Fact]
    public async Task UpdateCard_NewNumberDropsNumberTokenAndExpiration()
    {
        var model = new ContactCard { ContactCardId = 31, OrganizationId = OrganizationId, OfficeId = OfficeId };
        var existing = new ContactCard { ContactCardId = 31, CardNumber = CipherBase64, LastFour = "4242", ExpirationDate = "12/30", NumberConsentId = 9 };

        await CreateManager().UpdateContactCardAsync(model, "5555444433331111", existing);

        Assert.Equal("1111", model.LastFour);
        Assert.Null(model.ExpirationDate);
        Assert.Null(model.NumberConsentId);
        _contactRepository.Verify(r => r.UpdateContactCardByIdAsync(model, Cipher), Times.Once);
    }

    [Fact]
    public async Task SyncContactCard_Cases()
    {
        var manager = CreateManager();

        Assert.Equal(7, await manager.SyncContactCardAsync(OrganizationId, OfficeId, 7, null));

        Assert.Null(await manager.SyncContactCardAsync(OrganizationId, OfficeId, 7, new ContactCard { CardName = " ", CardNumber = "" }));
        _contactRepository.Verify(r => r.DeleteContactCardByIdAsync(7, OrganizationId, OfficeId), Times.Once);

        Assert.Equal(7, await manager.SyncContactCardAsync(OrganizationId, OfficeId, 7, new ContactCard { CardName = "Visa", CardNumber = "4111111111114242" }));
        _contactRepository.Verify(r => r.UpdateContactCardByIdAsync(It.IsAny<ContactCard>(), It.IsAny<byte[]?>()), Times.Never);

        Assert.Equal(31, await manager.SyncContactCardAsync(OrganizationId, OfficeId, null, new ContactCard { CardName = "Visa", CardNumber = "4111111111114242" }));
    }

    [Fact]
    public async Task SyncContactCard_UpdatesExistingCard()
    {
        _contactRepository.Setup(r => r.GetContactCardByIdAsync(7, OrganizationId, OfficeId)).ReturnsAsync(new ContactCard { ContactCardId = 7, CardNumber = CipherBase64, LastFour = "4242" });

        var result = await CreateManager().SyncContactCardAsync(OrganizationId, OfficeId, 7, new ContactCard { CardName = "Visa", CardNumber = "****4242" });

        Assert.Equal(7, result);
        _contactRepository.Verify(r => r.UpdateContactCardByIdAsync(It.Is<ContactCard>(c => c.ContactCardId == 7 && c.CardName == "Visa"), It.IsAny<byte[]?>()), Times.Once);
    }

    [Fact]
    public async Task ResolveSavedContactCardId_DropsMissingCard()
    {
        var manager = CreateManager();

        Assert.Null(await manager.ResolveSavedContactCardIdAsync(OrganizationId, OfficeId, null, 7, null));

        _contactRepository.Setup(r => r.GetContactCardByIdAsync(7, OrganizationId, OfficeId)).ReturnsAsync(new ContactCard { ContactCardId = 7 });
        Assert.Equal(7, await manager.ResolveSavedContactCardIdAsync(OrganizationId, OfficeId, null, 7, null));
        Assert.Equal(7, await manager.ResolveSavedContactCardIdAsync(OrganizationId, OfficeId, 7, 99, null));
        Assert.Null(await manager.ResolveSavedContactCardIdAsync(OrganizationId, OfficeId, null, null, null));
    }

    [Fact]
    public async Task GetContactCardForContact_OnlyLinkedOrDefault()
    {
        var contact = new Contact { ContactId = Guid.NewGuid(), OrganizationId = OrganizationId, OfficeId = OfficeId, ContactCardId = 8 };
        _contactRepository.Setup(r => r.GetContactCardByIdAsync(7, OrganizationId, OfficeId)).ReturnsAsync(new ContactCard { ContactCardId = 7, ContactId = contact.ContactId });
        _contactRepository.Setup(r => r.GetContactCardByIdAsync(8, OrganizationId, OfficeId)).ReturnsAsync(new ContactCard { ContactCardId = 8, ContactId = null });
        _contactRepository.Setup(r => r.GetContactCardByIdAsync(9, OrganizationId, OfficeId)).ReturnsAsync(new ContactCard { ContactCardId = 9, ContactId = Guid.NewGuid() });
        var manager = CreateManager();

        Assert.NotNull(await manager.GetContactCardForContactAsync(contact, 7));
        Assert.NotNull(await manager.GetContactCardForContactAsync(contact, 8));
        Assert.Null(await manager.GetContactCardForContactAsync(contact, 9));
        Assert.Null(await manager.GetContactCardForContactAsync(contact, 10));
    }

    [Fact]
    public async Task SaveNumberCard_FirstCardBecomesDefault()
    {
        var contact = new Contact { ContactId = Guid.NewGuid(), OrganizationId = OrganizationId, OfficeId = OfficeId, ContactCardId = null };
        _contactRepository.Setup(r => r.GetContactCardsByContactIdAsync(contact.ContactId, OrganizationId)).ReturnsAsync(new List<ContactCard>());
        var numberCard = new ContactCard { NumberConsentId = 55, LastFour = "4242" };

        var saved = await CreateManager().SaveNumberCardAsync(contact, numberCard, CurrentUser);

        Assert.True(numberCard.IsExternallyStored);
        Assert.Equal(contact.ContactId, numberCard.ContactId);
        Assert.True(saved.IsDefault);
        Assert.Equal(31, contact.ContactCardId);
        _contactRepository.Verify(r => r.CreateContactCardAsync(numberCard, It.Is<byte[]?>(b => b == null)), Times.Once);
        _contactRepository.Verify(r => r.SetDefaultContactCardAsync(31, contact.ContactId, OrganizationId), Times.Once);
    }

    [Fact]
    public async Task SaveNumberCard_SameConsentUpdatesAndKeepsDefault()
    {
        var contact = new Contact { ContactId = Guid.NewGuid(), OrganizationId = OrganizationId, OfficeId = OfficeId, ContactCardId = 12 };
        _contactRepository.Setup(r => r.GetContactCardsByContactIdAsync(contact.ContactId, OrganizationId)).ReturnsAsync(new List<ContactCard> { new() { ContactCardId = 12, OfficeId = OfficeId }, new() { ContactCardId = 20, OfficeId = 6, NumberConsentId = 55 } });
        var numberCard = new ContactCard { NumberConsentId = 55 };

        await CreateManager().SaveNumberCardAsync(contact, numberCard, CurrentUser);

        Assert.Equal(20, numberCard.ContactCardId);
        Assert.Equal(6, numberCard.OfficeId);
        Assert.Equal(12, contact.ContactCardId);
        _contactRepository.Verify(r => r.UpdateContactCardByIdAsync(numberCard, It.Is<byte[]?>(b => b == null)), Times.Once);
        _contactRepository.Verify(r => r.SetDefaultContactCardAsync(It.IsAny<int>(), It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task PromoteNewestCard()
    {
        var contact = new Contact { ContactId = Guid.NewGuid(), OrganizationId = OrganizationId, OfficeId = OfficeId };
        _contactRepository.Setup(r => r.GetContactCardsByContactIdAsync(contact.ContactId, OrganizationId)).ReturnsAsync(new List<ContactCard> { new() { ContactCardId = 3 }, new() { ContactCardId = 9 }, new() { ContactCardId = 5 } });

        await CreateManager().PromoteNewestCardAsync(contact);

        Assert.Equal(9, contact.ContactCardId);
        _contactRepository.Verify(r => r.SetDefaultContactCardAsync(9, contact.ContactId, OrganizationId), Times.Once);
    }

    #region Private Helpers

    private void UseNumberIntegration()
    {
        _organizationRepository.Setup(r => r.GetAccountingOfficeByIdAsync(OrganizationId, OfficeId)).ReturnsAsync(new AccountingOffice { OrganizationId = OrganizationId, OfficeId = OfficeId, PaymentIntegrationTypeId = (int)PaymentIntegrationType.Number });
    }

    private ContactManager CreateManager()
    {
        return new ContactManager(_contactRepository.Object, null!, null!, null!, _organizationRepository.Object, _encryptionService.Object, null!, NullLogger<ContactManager>.Instance);
    }

    #endregion
}
