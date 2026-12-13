using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Leads;

namespace RentAll.Test;

/// <summary>
/// PropertyManager owner form create/update (the default agreement split and owner lead sync), moved out of CommonController.
/// </summary>
public class PropertyManagerOwnerFormTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private const int OfficeId = 2;

    private readonly Mock<IPropertyRepository> _propertyRepository = new();
    private readonly Mock<IOrganizationRepository> _organizationRepository = new();
    private readonly Mock<ILeadRepository> _leadRepository = new();
    private PropertyAgreement? _createdAgreement;

    public PropertyManagerOwnerFormTests()
    {
        _propertyRepository.Setup(r => r.CreateAsync(It.IsAny<Property>())).ReturnsAsync((Property p) => { p.PropertyId = Guid.NewGuid(); return p; });
        _propertyRepository.Setup(r => r.UpdateByIdAsync(It.IsAny<Property>())).ReturnsAsync((Property p) => p);
        _propertyRepository.Setup(r => r.CreatePropertyAgreementAsync(It.IsAny<PropertyAgreement>())).Callback((PropertyAgreement a) => _createdAgreement = a).ReturnsAsync((PropertyAgreement a) => a);
    }

    [Fact]
    public async Task NewPropertyGetsSeventyThirtyAgreementAndSyncsOwnerLead()
    {
        var owner = new LeadOwner { OrganizationId = OrganizationId, OfficeId = 1, PropertyCode = null };
        var property = new Property { OrganizationId = OrganizationId, OfficeId = OfficeId, PropertyCode = " P200 " };

        await CreateManager().CreateOwnerFormPropertyAsync(owner, property);

        Assert.NotNull(_createdAgreement);
        Assert.Equal(70m, _createdAgreement!.RevenueSplitOwner);
        Assert.Equal(30m, _createdAgreement.RevenueSplitOffice);
        Assert.Equal(property.PropertyId, _createdAgreement.PropertyId);
        Assert.Equal("P200", owner.PropertyCode);
        Assert.Equal(OfficeId, owner.OfficeId);
        _leadRepository.Verify(r => r.UpdateOwnerByIdAsync(owner), Times.Once);
    }

    [Fact]
    public async Task UpdatedPropertyGetsSeventyFiveTwentyFiveAndKeepsAllowanceAndDeletedFlag()
    {
        var propertyId = Guid.NewGuid();
        var owner = new LeadOwner { OrganizationId = OrganizationId, OfficeId = OfficeId, PropertyCode = "P200" };
        var existing = new Property { PropertyId = propertyId, OrganizationId = OrganizationId, OfficeId = OfficeId, PropertyCode = "P200", MonthlyUtilityAllowance = 150m, IsDeleted = true };
        var property = new Property { PropertyId = propertyId, OrganizationId = OrganizationId, OfficeId = OfficeId, PropertyCode = "P200", MonthlyUtilityAllowance = 0m, IsDeleted = false };

        await CreateManager().UpdateOwnerFormPropertyAsync(owner, property, existing);

        Assert.Equal(150m, property.MonthlyUtilityAllowance);
        Assert.True(property.IsDeleted);
        Assert.NotNull(_createdAgreement);
        Assert.Equal(75m, _createdAgreement!.RevenueSplitOwner);
        Assert.Equal(25m, _createdAgreement.RevenueSplitOffice);
        _leadRepository.Verify(r => r.UpdateOwnerByIdAsync(It.IsAny<LeadOwner>()), Times.Never);
    }

    [Fact]
    public async Task ExistingAgreementIsNotReplaced()
    {
        var propertyId = Guid.NewGuid();
        _propertyRepository.Setup(r => r.GetPropertyAgreementByPropertyIdAsync(propertyId)).ReturnsAsync(new PropertyAgreement { PropertyId = propertyId });
        var owner = new LeadOwner { OrganizationId = OrganizationId, OfficeId = OfficeId, PropertyCode = "P200" };
        var existing = new Property { PropertyId = propertyId, OrganizationId = OrganizationId, OfficeId = OfficeId, PropertyCode = "P200" };
        var property = new Property { PropertyId = propertyId, OrganizationId = OrganizationId, OfficeId = OfficeId, PropertyCode = "P200" };

        await CreateManager().UpdateOwnerFormPropertyAsync(owner, property, existing);

        Assert.Null(_createdAgreement);
    }

    #region Private Helpers

    private PropertyManager CreateManager()
    {
        return new PropertyManager(_propertyRepository.Object, null!, _organizationRepository.Object, null!, null!, null!, _leadRepository.Object, null!, NullLogger<PropertyManager>.Instance);
    }

    #endregion
}
