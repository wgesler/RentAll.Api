using RentAll.Api.Dtos.Contacts.ContactBanks;
using RentAll.Api.Dtos.Contacts.ContactCards;
using RentAll.Domain.Helpers;
using RentAll.Domain.Models.Common;

namespace RentAll.Api.Dtos.Contacts;

public class UpdateContactDto
{
    public Guid ContactId { get; set; }
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public List<int> OfficeAccess { get; set; } = new List<int>();
    public string ContactCode { get; set; } = string.Empty;
    public string? ExternalRefNo { get; set; }
    public Guid? UserId { get; set; }
    public int EntityTypeId { get; set; }
    public int OwnerTypeId { get; set; }
    public int VendorTypeId { get; set; }
    public List<string> Properties { get; set; } = new List<string>();
    public string? CompanyName { get; set; }
    public string? CompanyEmail { get; set; }
    public string? DisplayName { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? PreferredName { get; set; }
    public string? Address1 { get; set; }
    public string? Address2 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Zip { get; set; }
    public string? Phone { get; set; }
    public string? Extension { get; set; }
    public string Email { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Notes { get; set; }
    public bool IsInternational { get; set; }
    public int? Markup { get; set; }
    public int? PaymentTermsId { get; set; }
    public int? ProrateTypeId { get; set; }
    public int? InvoiceMethodTypeId { get; set; }
    public bool? IncludeTermsOnInvoiceLines { get; set; }
    public int? ChargeGroupingId { get; set; }
    public string? InsurancePath { get; set; }
    public DateOnly? InsuranceExpiration { get; set; }
    public FileDetails? InsuranceFileDetails { get; set; }
    public int? PropertyManagedBy { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public int? FederalTaxClassificationId { get; set; }
    public int? OwnerIdTypeId { get; set; }
    public string? IdentificationNumber { get; set; }
    public int? OwnerDocumentId { get; set; }
    public string? DocumentFront { get; set; }
    public FileDetails? DocumentFrontFileDetails { get; set; }
    public string? DocumentBack { get; set; }
    public FileDetails? DocumentBackFileDetails { get; set; }
    public string? W9Path { get; set; }
    public FileDetails? W9FileDetails { get; set; }
    public int? ContactCardId { get; set; }
    public UpsertContactCardDto? ContactCard { get; set; }
    public UpsertContactBankDto? ContactBank { get; set; }
    public bool IsOwnerReady { get; set; }
    public int? OwnerLeadId { get; set; }
    public bool IsActive { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (ContactId == Guid.Empty)
            return (false, "Contact is required.");

        if (string.IsNullOrWhiteSpace(ContactCode))
            return (false, "Contact code is required.");

        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (OfficeId <= 0)
            return (false, "Office is required.");

        if (EntityTypeId <= 0)
            return (false, "Contact type is required.");

        if (!string.IsNullOrWhiteSpace(ExternalRefNo) && ExternalRefNo.Trim().Length > 100)
            return (false, "External reference number must be 100 characters or fewer.");

        if (string.IsNullOrWhiteSpace(Email))
            return (false, "Email is required.");

        if (OfficeAccess == null || !OfficeAccess.Any())
            return (false, "Office access is required.");

        // Validate enum values
        if (!Enum.IsDefined(typeof(EntityType), EntityTypeId))
            return (false, "Please select a valid contact type.");

        if (!Enum.IsDefined(typeof(OwnerType), OwnerTypeId))
            return (false, "Please select a valid owner type.");

        if (!Enum.IsDefined(typeof(VendorType), VendorTypeId))
            return (false, "Please select a valid vendor type.");

        if (PaymentTermsId.HasValue && !Enum.IsDefined(typeof(TermType), PaymentTermsId.Value))
            return (false, "Please select valid payment terms.");

        if (ProrateTypeId.HasValue && !Enum.IsDefined(typeof(ProrateType), ProrateTypeId.Value))
            return (false, "Please select a valid prorate type.");

        if (InvoiceMethodTypeId.HasValue && !Enum.IsDefined(typeof(InvoiceMethod), InvoiceMethodTypeId.Value))
            return (false, "Please select a valid invoice method.");
        if (ChargeGroupingId.HasValue && !Enum.IsDefined(typeof(ChargeGrouping), ChargeGroupingId.Value))
            return (false, "Please select a valid charge grouping.");

        if (FederalTaxClassificationId.HasValue && !Enum.IsDefined(typeof(FederalTaxType), FederalTaxClassificationId.Value))
            return (false, "Please select a valid federal tax classification.");

        if (OwnerIdTypeId.HasValue && !Enum.IsDefined(typeof(OwnerIdType), OwnerIdTypeId.Value))
            return (false, "Please select a valid owner ID type.");

        if (OwnerDocumentId.HasValue && !Enum.IsDefined(typeof(OwnerDocumentType), OwnerDocumentId.Value))
            return (false, "Please select a valid owner document.");

        if (PropertyManagedBy.HasValue && !Enum.IsDefined(typeof(PropertyManagerType), PropertyManagedBy.Value))
            return (false, "Please select a valid property manager.");

        var identificationNumber = ContactIdentification.NormalizeIdentificationNumber(IdentificationNumber);
        if (identificationNumber != null && identificationNumber.Length > 9)
            return (false, "Identification number must be 9 characters or fewer, not counting hyphens.");


        if (ContactBank != null)
        {
            var (bankIsValid, bankError) = ContactBank.IsValid();
            if (!bankIsValid)
                return (false, bankError);
        }

        if (ContactCard != null)
        {
            var requireCardNumber = ContactCard.ContactCardId is not > 0 && ContactCardId is not > 0;
            var (cardIsValid, cardError) = ContactCard.IsValid(requireCardNumber);
            if (!cardIsValid)
                return (false, cardError);
        }

        return (true, null);
    }

    public Contact ToModel(Guid currentUser)
    {
        return new Contact
        {
            ContactId = ContactId,
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            ContactCode = ContactCode,
            ExternalRefNo = string.IsNullOrWhiteSpace(ExternalRefNo) ? null : ExternalRefNo.Trim(),
            UserId = UserId,
            EntityType = (EntityType)EntityTypeId,
            OwnerType = (OwnerType)OwnerTypeId,
            VendorType = (VendorType)VendorTypeId,
            CompanyName = CompanyName,
            CompanyEmail = CompanyEmail,
            Properties = Properties ?? new List<string>(),
            DisplayName = DisplayName,
            FirstName = FirstName,
            LastName = LastName,
            PreferredName = PreferredName,
            OfficeAccess = OfficeAccess,
            Address1 = Address1,
            Address2 = Address2,
            City = City,
            State = State,
            Zip = Zip,
            Phone = Phone,
            Extension = Extension,
            Email = Email,
            Rating = Rating,
            Notes = Notes,
            IsInternational = IsInternational,
            Markup = Markup,
            PaymentTerms = (TermType)(PaymentTermsId ?? (int)TermType.DueOnReceipt),
            // Not sent: tenants prorate the second month, everyone else the first (as new reservations do).
            ProrateType = (ProrateType)(ProrateTypeId ?? (EntityTypeId == (int)EntityType.Tenant ? (int)ProrateType.SecondMonth : (int)ProrateType.FirstMonth)),
            InvoiceMethod = (InvoiceMethod)(InvoiceMethodTypeId ?? (int)InvoiceMethod.Create),
            IncludeTermsOnInvoiceLines = IncludeTermsOnInvoiceLines ?? false,
            ChargeGrouping = (ChargeGrouping)(ChargeGroupingId ?? 0),
            InsurancePath = InsurancePath,
            InsuranceExpiration = InsuranceExpiration,
            PropertyManagedBy = PropertyManagedBy.HasValue ? (PropertyManagerType)PropertyManagedBy.Value : null,
            DateOfBirth = DateOfBirth,
            FederalTaxClassification = FederalTaxClassificationId.HasValue ? (FederalTaxType)FederalTaxClassificationId.Value : null,
            OwnerIdType = OwnerIdTypeId.HasValue ? (OwnerIdType)OwnerIdTypeId.Value : null,
            IdentificationNumber = ContactIdentification.NormalizeIdentificationNumber(IdentificationNumber),
            OwnerDocument = OwnerDocumentId.HasValue ? (OwnerDocumentType)OwnerDocumentId.Value : null,
            DocumentFront = DocumentFront,
            DocumentBack = DocumentBack,
            W9Path = W9Path,
            ContactCardId = ContactCardId,
            IsOwnerReady = IsOwnerReady,
            OwnerLeadId = OwnerLeadId,
            IsActive = IsActive,
            ModifiedBy = currentUser
        };
    }
}
