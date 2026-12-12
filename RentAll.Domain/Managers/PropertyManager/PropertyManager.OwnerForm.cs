using RentAll.Domain.Enums;
using RentAll.Domain.Helpers;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Leads;

namespace RentAll.Domain.Managers;

public partial class PropertyManager
{
    #region Owner Form
    // The property an owner fills in on the public owner form. A property with the same code in the same office is updated;
    // otherwise a new one is created. Either way the owner lead follows the property's code and office, and the property
    // gets a default agreement if it has none.

    /// <summary>The property with this code in this office, or null (a property with the same code in another office doesn't count).</summary>
    public async Task<Property?> FindOwnerFormPropertyAsync(string propertyCode, Guid organizationId, int officeId)
    {
        var existingProperty = await _propertyRepository.GetPropertyByCodeAsync(propertyCode, organizationId);
        if (existingProperty != null && existingProperty.OfficeId != officeId)
            return null;
        return existingProperty;
    }

    /// <summary>Creates the property with the office's default utility allowance.</summary>
    public async Task<Property> CreateOwnerFormPropertyAsync(LeadOwner owner, Property property)
    {
        var propertyOffice = await _organizationRepository.GetOfficeByIdAsync(property.OfficeId, owner.OrganizationId);
        if (propertyOffice != null)
            property.MonthlyUtilityAllowance = UtilityAllowanceDefault.ForProperty(propertyOffice, property.PropertyType, property.Bedrooms);
        var created = await _propertyRepository.CreateAsync(property);
        await SyncOwnerLeadToPropertyAsync(owner, created);
        await EnsureOwnerFormAgreementAsync(created, ownerSplit: 70m, officeSplit: 30m);
        return created;
    }

    /// <summary>Updates the property, keeping its utility allowance and deleted flag; its owner contacts move with an office change.</summary>
    public async Task<Property> UpdateOwnerFormPropertyAsync(LeadOwner owner, Property property, Property existingProperty)
    {
        property.MonthlyUtilityAllowance = existingProperty.MonthlyUtilityAllowance;
        property.IsDeleted = existingProperty.IsDeleted;
        if (existingProperty.OfficeId != property.OfficeId)
            await UpdatePropertyOfficeAsync(property, Guid.Empty);

        var updated = await _propertyRepository.UpdateByIdAsync(property);
        await SyncOwnerLeadToPropertyAsync(owner, updated);
        await EnsureOwnerFormAgreementAsync(updated, ownerSplit: 75m, officeSplit: 25m);
        return updated;
    }

    private async Task SyncOwnerLeadToPropertyAsync(LeadOwner owner, Property property)
    {
        var normalizedCode = (property.PropertyCode ?? string.Empty).Trim();
        var ownerChanged = false;
        if (!string.IsNullOrWhiteSpace(normalizedCode) &&
            !string.Equals((owner.PropertyCode ?? string.Empty).Trim(), normalizedCode, StringComparison.OrdinalIgnoreCase))
        {
            owner.PropertyCode = normalizedCode;
            ownerChanged = true;
        }
        if (property.OfficeId > 0 && owner.OfficeId != property.OfficeId)
        {
            owner.OfficeId = property.OfficeId;
            ownerChanged = true;
        }
        if (ownerChanged)
            await _leadRepository.UpdateOwnerByIdAsync(owner);
    }

    // The default split is 70/30 for a new property and 75/25 for an existing one, as it has always been here.
    private async Task EnsureOwnerFormAgreementAsync(Property property, decimal ownerSplit, decimal officeSplit)
    {
        if (property.PropertyId == Guid.Empty || property.OfficeId <= 0)
            return;

        var existingAgreement = await _propertyRepository.GetPropertyAgreementByPropertyIdAsync(property.PropertyId);
        if (existingAgreement != null)
            return;

        await _propertyRepository.CreatePropertyAgreementAsync(new PropertyAgreement
        {
            PropertyId = property.PropertyId,
            OrganizationId = property.OrganizationId,
            OfficeId = property.OfficeId,
            ManagementFeeType = ManagementFeeType.FlatRate,
            FlatRateAmount = 0m,
            W9Path = null,
            InsurancePath = null,
            InsuranceExpiration = null,
            AgreementPath = null,
            Markup = 25,
            RevenueSplitOwner = ownerSplit,
            RevenueSplitOffice = officeSplit,
            WorkingCapitalBalance = 0m,
            LinenAndTowelFee = 0m,
            HourlyLaborCost = 0m,
            BankName = null,
            RoutingNumber = null,
            AccountNumber = null,
            OwnerPaymentType = OwnerPaymentType.Ach,
            Notes = null,
            AgreementLines = new List<AgreementLine>()
        });
    }
    #endregion
}
