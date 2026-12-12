using System.Text.Json;

namespace RentAll.Api.Controllers;

public partial class PropertyController
{
    #region External Contacts
    // Property owners and vendor from the external API: each contact is validated (its own field-labelled errors),
    // then ContactManager updates or creates it.

    private async Task<(bool Success, Guid? Owner1Id, Guid? Owner2Id, Guid? Owner3Id, Guid? PropertyVendorContactId, string? ErrorMessage)> ResolveExternalPropertyContactsAsync(CreateExternalPropertyDto dto, ExternalPropertyIntakeContext context, Guid currentUser)
    {
        var leaseType = (PropertyLeaseType)dto.PropertyLeaseTypeId;
        Guid? owner1Id = null;
        Guid? owner2Id = null;
        Guid? owner3Id = null;
        Guid? propertyVendorContactId = null;

        if (leaseType is PropertyLeaseType.Direct or PropertyLeaseType.ThirdParty)
        {
            var vendorResult = await UpsertExternalVendorAsync(dto.Vendor!, context.OrganizationId, context.OfficeId, currentUser);
            if (!vendorResult.Success)
                return (false, null, null, null, null, vendorResult.ErrorMessage);
            propertyVendorContactId = vendorResult.ContactId;
        }

        if (dto.Owner1 != null)
        {
            var owner1Result = await UpsertExternalOwnerAsync(dto.Owner1, context.OrganizationId, context.OfficeId, currentUser, "Owner1");
            if (!owner1Result.Success)
                return (false, null, null, null, null, owner1Result.ErrorMessage);
            owner1Id = owner1Result.Contact?.ContactId;
        }

        if (dto.Owner2 != null)
        {
            var owner2Result = await UpsertExternalOwnerAsync(dto.Owner2, context.OrganizationId, context.OfficeId, currentUser, "Owner2");
            if (!owner2Result.Success)
                return (false, null, null, null, null, owner2Result.ErrorMessage);
            owner2Id = owner2Result.Contact?.ContactId;
        }

        if (dto.Owner3 != null)
        {
            var owner3Result = await UpsertExternalOwnerAsync(dto.Owner3, context.OrganizationId, context.OfficeId, currentUser, "Owner3");
            if (!owner3Result.Success)
                return (false, null, null, null, null, owner3Result.ErrorMessage);
            owner3Id = owner3Result.Contact?.ContactId;
        }

        return (true, owner1Id, owner2Id, owner3Id, propertyVendorContactId, null);
    }

    private async Task<(bool Success, string? ErrorMessage)> TryApplyExternalContactPatchesAsync(JsonElement body, ExternalPropertyIntakeContext context, UpdatePropertyDto updateDto, Guid currentUser)
    {
        if (ExternalPropertyIntakeJson.TryGetContact(body, "owner1", out var owner1))
        {
            var owner1Result = await UpsertExternalOwnerAsync(owner1, context.OrganizationId, context.OfficeId, currentUser, "Owner1");
            if (!owner1Result.Success)
                return (false, owner1Result.ErrorMessage);
            updateDto.Owner1Id = owner1Result.Contact?.ContactId;
        }

        if (ExternalPropertyIntakeJson.TryGetContact(body, "owner2", out var owner2))
        {
            var owner2Result = await UpsertExternalOwnerAsync(owner2, context.OrganizationId, context.OfficeId, currentUser, "Owner2");
            if (!owner2Result.Success)
                return (false, owner2Result.ErrorMessage);
            updateDto.Owner2Id = owner2Result.Contact?.ContactId;
        }

        if (ExternalPropertyIntakeJson.TryGetContact(body, "owner3", out var owner3))
        {
            var owner3Result = await UpsertExternalOwnerAsync(owner3, context.OrganizationId, context.OfficeId, currentUser, "Owner3");
            if (!owner3Result.Success)
                return (false, owner3Result.ErrorMessage);
            updateDto.Owner3Id = owner3Result.Contact?.ContactId;
        }

        if (ExternalPropertyIntakeJson.TryGetContact(body, "vendor", out var vendor))
        {
            var vendorResult = await UpsertExternalVendorAsync(vendor, context.OrganizationId, context.OfficeId, currentUser);
            if (!vendorResult.Success)
                return (false, vendorResult.ErrorMessage);
            updateDto.VendorId = vendorResult.ContactId;
        }

        return (true, null);
    }

    private async Task<(bool Success, bool Updated, Contact? Contact, string? ErrorMessage)> UpsertExternalOwnerAsync(ExternalPropertyContactDto owner, Guid organizationId, int officeId, Guid currentUser, string fieldLabel = "Owner")
    {
        var (isValid, validationError) = owner.IsValid(fieldLabel);
        if (!isValid)
            return (false, false, null, validationError);

        return await _contactManager.UpsertExternalOwnerAsync(owner.ToModel(), organizationId, officeId, currentUser, fieldLabel);
    }

    private async Task<(bool Success, Guid? ContactId, string? ErrorMessage)> UpsertExternalVendorAsync(ExternalPropertyContactDto vendor, Guid organizationId, int officeId, Guid currentUser)
    {
        var (isValid, validationError) = vendor.IsValid("Vendor");
        if (!isValid)
            return (false, null, validationError);

        return await _contactManager.UpsertExternalVendorAsync(vendor.ToModel(), organizationId, officeId, currentUser);
    }
    #endregion
}
