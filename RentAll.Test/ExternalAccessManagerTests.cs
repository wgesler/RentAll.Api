using Moq;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;

namespace RentAll.Test;

/// <summary>
/// ExternalAccessManager.CheckPropertyApiAccessAsync: who may call the external property API.
/// </summary>
public class ExternalAccessManagerTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private const string SecretName = "external-property-api-key--chbo";
    private const string GoodKey = "good-key";

    private readonly Mock<IOrganizationRepository> _organizationRepository = new();
    private readonly Mock<IContactRepository> _contactRepository = new();
    private readonly Mock<IExternalApiKeyService> _externalApiKeyService = new();

    public ExternalAccessManagerTests()
    {
        _organizationRepository.Setup(r => r.GetOrganizationByIdAsync(OrganizationId)).ReturnsAsync(new Organization { OrganizationId = OrganizationId, SuffixKeyName = "chbo" });
        _externalApiKeyService.Setup(s => s.IsApiKeyValidAsync(GoodKey, SecretName, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _organizationRepository.Setup(r => r.GetOfficeByIdAsync(9, OrganizationId)).ReturnsAsync(new Office { OfficeId = 9, Name = "Denver" });
    }

    [Fact]
    public async Task UnknownOrganization()
    {
        var status = await CreateManager().CheckPropertyApiAccessAsync(Guid.NewGuid(), GoodKey);

        Assert.Equal(ExternalAccessStatus.InvalidOrganization, status);
    }

    [Fact]
    public async Task WrongApiKey()
    {
        var status = await CreateManager().CheckPropertyApiAccessAsync(OrganizationId, "wrong-key");

        Assert.Equal(ExternalAccessStatus.InvalidApiKey, status);
        _externalApiKeyService.Verify(s => s.IsApiKeyValidAsync("wrong-key", SecretName, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task OfficeNotInOrganization()
    {
        var status = await CreateManager().CheckPropertyApiAccessAsync(OrganizationId, GoodKey, officeId: 5);

        Assert.Equal(ExternalAccessStatus.InvalidOffice, status);
    }

    [Fact]
    public async Task EmptyVendorIdIsVendorRequired()
    {
        var status = await CreateManager().CheckPropertyApiAccessAsync(OrganizationId, GoodKey, officeId: 9, partnerVendorId: Guid.Empty);

        Assert.Equal(ExternalAccessStatus.VendorRequired, status);
    }

    [Fact]
    public async Task UnknownVendor()
    {
        var status = await CreateManager().CheckPropertyApiAccessAsync(OrganizationId, GoodKey, officeId: 9, partnerVendorId: Guid.NewGuid());

        Assert.Equal(ExternalAccessStatus.InvalidVendor, status);
    }

    [Fact]
    public async Task ContactThatIsNotAVendor()
    {
        var ownerId = Guid.NewGuid();
        _contactRepository.Setup(r => r.GetContactByIdsAsync(ownerId, OrganizationId)).ReturnsAsync(new Contact { ContactId = ownerId, EntityType = EntityType.Owner });

        var status = await CreateManager().CheckPropertyApiAccessAsync(OrganizationId, GoodKey, officeId: 9, partnerVendorId: ownerId);

        Assert.Equal(ExternalAccessStatus.InvalidVendor, status);
    }

    [Fact]
    public async Task ValidOfficeAndVendorAreAllowed()
    {
        var vendorId = Guid.NewGuid();
        _contactRepository.Setup(r => r.GetContactByIdsAsync(vendorId, OrganizationId)).ReturnsAsync(new Contact { ContactId = vendorId, EntityType = EntityType.Vendor });

        var status = await CreateManager().CheckPropertyApiAccessAsync(OrganizationId, GoodKey, officeId: 9, partnerVendorId: vendorId);

        Assert.Equal(ExternalAccessStatus.Allowed, status);
    }

    [Fact]
    public async Task NoOfficeOrVendorSkipsThoseChecks()
    {
        var status = await CreateManager().CheckPropertyApiAccessAsync(OrganizationId, GoodKey);

        Assert.Equal(ExternalAccessStatus.Allowed, status);
        _organizationRepository.Verify(r => r.GetOfficeByIdAsync(It.IsAny<int>(), It.IsAny<Guid>()), Times.Never);
        _contactRepository.Verify(r => r.GetContactByIdsAsync(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
    }

    #region Private Helpers

    private ExternalAccessManager CreateManager()
    {
        return new ExternalAccessManager(_organizationRepository.Object, _contactRepository.Object, _externalApiKeyService.Object);
    }

    #endregion
}
