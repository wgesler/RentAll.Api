using RentAll.Domain.Enums;
using RentAll.Domain.Helpers;

namespace RentAll.Domain.Models;

/// <summary>
/// A contact as an outside system sends it (external API: contacts, property owners and vendor, reservation contacts),
/// with the rules for turning it into a new RentAll contact or applying it to an existing one.
/// </summary>
public class ExternalContact
{
    public string? ExternalRefNo { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Extension { get; set; }
    public string? PreferredName { get; set; }
    public string? Notes { get; set; }
    public bool? IsActive { get; set; }
    public bool? IsInternational { get; set; }
    public string? Address1 { get; set; }
    public string? Address2 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Zip { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public int? FederalTaxClassificationId { get; set; }
    public int? OwnerIdTypeId { get; set; }
    public string? IdentificationNumber { get; set; }
    public int? OwnerDocumentId { get; set; }
    public string? DocumentFront { get; set; }
    public string? DocumentBack { get; set; }
    public int? PropertyManagedBy { get; set; }
    public int EntityTypeId { get; set; }
    public int? OwnerTypeId { get; set; }
    public int? VendorTypeId { get; set; }
    public string? CompanyName { get; set; }
    // Company contacts only: default to companyName and email when not supplied.
    public string? DisplayName { get; set; }
    public string? CompanyEmail { get; set; }
    public string? BankName { get; set; }
    public string? RoutingNumber { get; set; }
    public string? AccountNumber { get; set; }
    public int? BankAccountTypeId { get; set; }
    public string? NameOnAccount { get; set; }
    public string? W9 { get; set; }

    public static bool IsAllowedContactEntityType(int entityTypeId) =>
        entityTypeId is (int)EntityType.Company or (int)EntityType.Owner or (int)EntityType.Tenant or (int)EntityType.Vendor;

    // Company contacts: display name and company email default to companyName and email.
    public void ApplyCompanyDefaults(Contact contact)
    {
        contact.DisplayName = TrimOrNull(DisplayName) ?? TrimOrNull(CompanyName) ?? contact.DisplayName;
        contact.CompanyEmail = TrimOrNull(CompanyEmail) ?? TrimOrNull(Email) ?? contact.CompanyEmail;
    }

    public Contact ToNewOwnerContactModel(Guid organizationId, int officeId, string contactCode, Guid currentUser)
    {
        var ownerType = ResolveOwnerType(required: true) ?? OwnerType.Individual;
        return new Contact
        {
            OrganizationId = organizationId,
            OfficeId = officeId,
            OfficeAccess = new List<int> { officeId },
            ContactCode = contactCode,
            ExternalRefNo = TrimOrNull(ExternalRefNo),
            EntityType = ResolveEntityType(EntityType.Owner),
            OwnerType = ownerType,
            VendorType = ResolveVendorType(VendorType.Individual),
            Properties = new List<string>(),
            CompanyName = TrimOrNull(CompanyName),
            FirstName = FirstName.Trim(),
            LastName = LastName.Trim(),
            Email = Email.Trim(),
            Phone = TrimOrNull(Phone),
            Extension = TrimOrNull(Extension),
            PreferredName = TrimOrNull(PreferredName),
            Notes = TrimOrNull(Notes),
            Address1 = TrimOrNull(Address1),
            Address2 = TrimOrNull(Address2),
            City = IsInternational == true ? null : TrimOrNull(City),
            State = IsInternational == true ? null : UsStateCode.Normalize(TrimOrNull(State)),
            Zip = IsInternational == true ? null : TrimOrNull(Zip),
            DateOfBirth = DateOfBirth,
            FederalTaxClassification = DefinedEnum<FederalTaxType>(FederalTaxClassificationId),
            OwnerIdType = DefinedEnum<OwnerIdType>(OwnerIdTypeId),
            IdentificationNumber = ContactIdentification.NormalizeIdentificationNumber(IdentificationNumber),
            OwnerDocument = DefinedEnum<OwnerDocumentType>(OwnerDocumentId),
            PropertyManagedBy = DefinedEnum<PropertyManagerType>(PropertyManagedBy),
            Rating = 0,
            IsInternational = IsInternational ?? false,
            Markup = 0,
            IsActive = IsActive ?? true,
            CreatedBy = currentUser
        };
    }

    public Contact ToNewCompanyContactModel(Guid organizationId, int officeId, string contactCode, Guid currentUser)
    {
        EntityTypeId = (int)EntityType.Company;
        var contact = ToNewOwnerContactModel(organizationId, officeId, contactCode, currentUser);
        contact.EntityType = EntityType.Company;
        return contact;
    }

    public Contact ToNewTenantContactModel(Guid organizationId, int officeId, string contactCode, Guid currentUser)
    {
        EntityTypeId = (int)EntityType.Tenant;
        var contact = ToNewOwnerContactModel(organizationId, officeId, contactCode, currentUser);
        contact.EntityType = EntityType.Tenant;
        contact.OwnerType = OwnerType.Individual;
        contact.VendorType = VendorType.Individual;
        ClearTenantCompanyPlaceholder(contact);
        return contact;
    }

    public Contact ToNewVendorContactModel(Guid organizationId, int officeId, string contactCode, Guid currentUser)
    {
        return new Contact
        {
            OrganizationId = organizationId,
            OfficeId = officeId,
            OfficeAccess = new List<int> { officeId },
            ContactCode = contactCode,
            ExternalRefNo = TrimOrNull(ExternalRefNo),
            EntityType = ResolveEntityType(EntityType.Vendor),
            OwnerType = ResolveOwnerType(required: false) ?? OwnerType.Individual,
            VendorType = ResolveVendorType(VendorType.Company),
            Properties = new List<string>(),
            CompanyName = TrimOrNull(CompanyName),
            FirstName = FirstName.Trim(),
            LastName = LastName.Trim(),
            Email = Email.Trim(),
            Phone = TrimOrNull(Phone),
            Extension = TrimOrNull(Extension),
            PreferredName = TrimOrNull(PreferredName),
            Notes = TrimOrNull(Notes),
            Address1 = TrimOrNull(Address1),
            Address2 = TrimOrNull(Address2),
            City = IsInternational == true ? null : TrimOrNull(City),
            State = IsInternational == true ? null : UsStateCode.Normalize(TrimOrNull(State)),
            Zip = IsInternational == true ? null : TrimOrNull(Zip),
            DateOfBirth = DateOfBirth,
            FederalTaxClassification = DefinedEnum<FederalTaxType>(FederalTaxClassificationId),
            OwnerIdType = DefinedEnum<OwnerIdType>(OwnerIdTypeId),
            IdentificationNumber = ContactIdentification.NormalizeIdentificationNumber(IdentificationNumber),
            OwnerDocument = DefinedEnum<OwnerDocumentType>(OwnerDocumentId),
            PropertyManagedBy = DefinedEnum<PropertyManagerType>(PropertyManagedBy),
            Rating = 0,
            IsInternational = IsInternational ?? false,
            Markup = 0,
            IsActive = IsActive ?? true,
            CreatedBy = currentUser
        };
    }

    public void ApplyToExistingVendorContact(Contact contact, int officeId, Guid modifiedBy)
    {
        contact.OfficeId = officeId;
        contact.OfficeAccess = [officeId];

        contact.FirstName = FirstName.Trim();
        contact.LastName = LastName.Trim();
        contact.Email = Email.Trim();
        contact.Phone = TrimOrNull(Phone) ?? contact.Phone;
        ApplyOptionalFields(contact);
        contact.Address1 = TrimOrNull(Address1) ?? contact.Address1;
        contact.Address2 = TrimOrNull(Address2) ?? contact.Address2;
        contact.City = TrimOrNull(City) ?? contact.City;
        contact.State = UsStateCode.Normalize(TrimOrNull(State)) ?? contact.State;
        contact.Zip = TrimOrNull(Zip) ?? contact.Zip;
        ClearUsAddressWhenInternational(contact);
        ApplyOwnerProfile(contact);
        if (!string.IsNullOrWhiteSpace(CompanyName))
            contact.CompanyName = CompanyName.Trim();
        if (VendorTypeId.HasValue && Enum.IsDefined(typeof(VendorType), VendorTypeId.Value))
            contact.VendorType = (VendorType)VendorTypeId.Value;
        var ownerType = ResolveOwnerType(required: false);
        if (ownerType.HasValue)
            contact.OwnerType = ownerType.Value;
        contact.ModifiedBy = modifiedBy;
    }

    public void ApplyToExistingOwnerContact(Contact contact, int officeId, Guid modifiedBy)
    {
        contact.OfficeId = officeId;
        contact.OfficeAccess = [officeId];

        contact.FirstName = FirstName.Trim();
        contact.LastName = LastName.Trim();
        contact.Email = Email.Trim();
        contact.Phone = TrimOrNull(Phone) ?? contact.Phone;
        ApplyOptionalFields(contact);
        contact.Address1 = TrimOrNull(Address1) ?? contact.Address1;
        contact.Address2 = TrimOrNull(Address2) ?? contact.Address2;
        contact.City = TrimOrNull(City) ?? contact.City;
        contact.State = UsStateCode.Normalize(TrimOrNull(State)) ?? contact.State;
        contact.Zip = TrimOrNull(Zip) ?? contact.Zip;
        ClearUsAddressWhenInternational(contact);
        ApplyOwnerProfile(contact);
        var ownerType = ResolveOwnerType(required: false);
        if (ownerType.HasValue)
            contact.OwnerType = ownerType.Value;
        if (!string.IsNullOrWhiteSpace(CompanyName))
            contact.CompanyName = CompanyName.Trim();
        ClearTenantCompanyPlaceholder(contact);
        if (VendorTypeId.HasValue && Enum.IsDefined(typeof(VendorType), VendorTypeId.Value))
            contact.VendorType = (VendorType)VendorTypeId.Value;
        contact.ModifiedBy = modifiedBy;
    }

    public EntityType ResolveEntityType(EntityType fallback) =>
        IsAllowedContactEntityType(EntityTypeId) ? (EntityType)EntityTypeId : fallback;

    private OwnerType? ResolveOwnerType(bool required)
    {
        if (OwnerTypeId.HasValue && Enum.IsDefined(typeof(OwnerType), OwnerTypeId.Value))
            return (OwnerType)OwnerTypeId.Value;

        if (!OwnerTypeId.HasValue && !required)
            return null;

        return string.IsNullOrWhiteSpace(CompanyName) ? OwnerType.Individual : OwnerType.Company;
    }

    private VendorType ResolveVendorType(VendorType fallback)
    {
        if (VendorTypeId.HasValue && Enum.IsDefined(typeof(VendorType), VendorTypeId.Value))
            return (VendorType)VendorTypeId.Value;

        return fallback;
    }

    private void ApplyOptionalFields(Contact contact)
    {
        var externalRefNo = TrimOrNull(ExternalRefNo);
        if (externalRefNo != null)
            contact.ExternalRefNo = externalRefNo;
        var preferredName = TrimOrNull(PreferredName);
        if (preferredName != null)
            contact.PreferredName = preferredName;
        var extension = TrimOrNull(Extension);
        if (extension != null)
            contact.Extension = extension;
        var notes = TrimOrNull(Notes);
        if (notes != null)
            contact.Notes = notes;
        if (IsActive.HasValue)
            contact.IsActive = IsActive.Value;
        if (IsInternational.HasValue)
            contact.IsInternational = IsInternational.Value;
    }

    // Clients have sent "N/A" as a tenant's company. Saved, it would show in place of the tenant's name everywhere.
    private static void ClearTenantCompanyPlaceholder(Contact contact)
    {
        if (contact.EntityType != EntityType.Tenant)
            return;

        if (IsNotApplicable(contact.CompanyName))
            contact.CompanyName = null;
        if (IsNotApplicable(contact.DisplayName))
            contact.DisplayName = null;
    }

    private static bool IsNotApplicable(string? value) => string.Equals(value?.Trim(), "N/A", StringComparison.OrdinalIgnoreCase);

    // International addresses use Address1/Address2 only, the same as the contact screen.
    private static void ClearUsAddressWhenInternational(Contact contact)
    {
        if (!contact.IsInternational)
            return;

        contact.City = null;
        contact.State = null;
        contact.Zip = null;
    }

    private void ApplyOwnerProfile(Contact contact)
    {
        if (DateOfBirth.HasValue)
            contact.DateOfBirth = DateOfBirth;
        if (FederalTaxClassificationId.HasValue && Enum.IsDefined(typeof(FederalTaxType), FederalTaxClassificationId.Value))
            contact.FederalTaxClassification = (FederalTaxType)FederalTaxClassificationId.Value;
        if (OwnerIdTypeId.HasValue && Enum.IsDefined(typeof(OwnerIdType), OwnerIdTypeId.Value))
            contact.OwnerIdType = (OwnerIdType)OwnerIdTypeId.Value;
        var identificationNumber = ContactIdentification.NormalizeIdentificationNumber(IdentificationNumber);
        if (identificationNumber != null)
            contact.IdentificationNumber = identificationNumber;
        if (OwnerDocumentId.HasValue && Enum.IsDefined(typeof(OwnerDocumentType), OwnerDocumentId.Value))
            contact.OwnerDocument = (OwnerDocumentType)OwnerDocumentId.Value;
        if (PropertyManagedBy.HasValue && Enum.IsDefined(typeof(PropertyManagerType), PropertyManagedBy.Value))
            contact.PropertyManagedBy = (PropertyManagerType)PropertyManagedBy.Value;
    }

    private static TEnum? DefinedEnum<TEnum>(int? value) where TEnum : struct, Enum =>
        value.HasValue && Enum.IsDefined(typeof(TEnum), value.Value) ? (TEnum)Enum.ToObject(typeof(TEnum), value.Value) : null;

    private static string? TrimOrNull(string? value)
    {
        var trimmed = (value ?? string.Empty).Trim();
        return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
    }
}
