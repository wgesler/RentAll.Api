using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RentAll.Domain.Helpers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Properties;

namespace RentAll.Test;

/// <summary>
/// PropertyManager listing share links and the property agreement's account number (encrypted, last four in clear).
/// </summary>
public class PropertyManagerShareAndAccountNumberTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid PropertyId = Guid.NewGuid();
    private static readonly byte[] Cipher = { 1, 2, 3 };

    private readonly Mock<IPropertyRepository> _propertyRepository = new();
    private readonly Mock<IEncryptionService> _encryptionService = new();

    public PropertyManagerShareAndAccountNumberTests()
    {
        _propertyRepository.Setup(r => r.UpsertPropertyListingShareByPropertyIdAsync(It.IsAny<PropertyListingShare>())).ReturnsAsync((PropertyListingShare share) => share);
        _encryptionService.Setup(s => s.EncryptAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(Cipher);
        _encryptionService.Setup(s => s.DecryptAsync(It.Is<byte[]>(b => b.SequenceEqual(Cipher)), It.IsAny<CancellationToken>())).ReturnsAsync("123456789");
    }

    [Fact]
    public async Task ListingShareLink_StoresOnlyTheHashForThirtyDays()
    {
        var (share, token) = await CreateManager().CreateListingShareLinkAsync(PropertyId, OrganizationId);

        Assert.Equal(ShareToken.ComputeSha256Hex(token), share.TokenHash);
        Assert.Equal(PropertyId, share.PropertyId);
        Assert.Equal(OrganizationId, share.OrganizationId);
        Assert.InRange(share.ExpiresOn, DateTimeOffset.UtcNow.AddDays(29.9), DateTimeOffset.UtcNow.AddDays(30.1));
    }

    [Fact]
    public async Task ProtectAccountNumber_ClearNumberIsEncrypted()
    {
        var agreement = new PropertyAgreement { PropertyId = PropertyId, AccountNumber = "1234-56789" };

        await CreateManager().ProtectAgreementAccountNumberAsync(agreement);

        _encryptionService.Verify(s => s.EncryptAsync("123456789", It.IsAny<CancellationToken>()), Times.Once);
        _propertyRepository.Verify(r => r.SaveEncryptedAgreementAccountNumberAsync(PropertyId, Cipher, "6789"), Times.Once);
        Assert.Null(agreement.AccountNumber);
        Assert.Equal("6789", agreement.AccountNumberLastFour);
    }

    [Fact]
    public async Task ProtectAccountNumber_MaskedNumberMeansUnchanged()
    {
        var agreement = new PropertyAgreement { PropertyId = PropertyId, AccountNumber = "*****6789", AccountNumberLastFour = "6789" };

        await CreateManager().ProtectAgreementAccountNumberAsync(agreement);

        Assert.Null(agreement.AccountNumber);
        Assert.Equal("6789", agreement.AccountNumberLastFour);
        _propertyRepository.Verify(r => r.SaveEncryptedAgreementAccountNumberAsync(It.IsAny<Guid>(), It.IsAny<byte[]>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task RevealAccountNumber()
    {
        var manager = CreateManager();

        Assert.Equal("12345678", await manager.RevealAgreementAccountNumberAsync(new PropertyAgreement { PropertyId = PropertyId, AccountNumber = "12345678" }));
        Assert.Equal(string.Empty, await manager.RevealAgreementAccountNumberAsync(new PropertyAgreement { PropertyId = PropertyId }));

        _propertyRepository.Setup(r => r.GetEncryptedAgreementAccountNumberAsync(PropertyId)).ReturnsAsync(Cipher);
        Assert.Equal("123456789", await manager.RevealAgreementAccountNumberAsync(new PropertyAgreement { PropertyId = PropertyId }));
    }

    #region Private Helpers

    private PropertyManager CreateManager()
    {
        return new PropertyManager(_propertyRepository.Object, null!, null!, null!, null!, null!, null!, _encryptionService.Object, NullLogger<PropertyManager>.Instance);
    }

    #endregion
}
