using RentAll.Api.Dtos.Properties.Properties;

namespace RentAll.Api.Dtos.Contacts;

public class ExternalContactBatchItemResultDto
{
    public int Index { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? ExternalRefNo { get; set; }
    public string? ContactCode { get; set; }
    public bool Success { get; set; }
    public bool Updated { get; set; }
    public string? ErrorMessage { get; set; }
    public ExternalContactResultDto? Contact { get; set; }
}

public class ExternalContactBatchResponseDto
{
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public List<ExternalContactBatchItemResultDto> Results { get; set; } = [];
}

// The contact as the client sent it, without bank, card or SSN/EIN data.
public class ExternalContactResultDto
{
    public int EntityTypeId { get; set; }
    public string? ExternalRefNo { get; set; }
    public int? OwnerTypeId { get; set; }
    public int? VendorTypeId { get; set; }
    public string? CompanyName { get; set; }
    public string? DisplayName { get; set; }
    public string? CompanyEmail { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? PreferredName { get; set; }
    public string? Address1 { get; set; }
    public string? Address2 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Zip { get; set; }
    public string? Phone { get; set; }
    public string? Extension { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public bool? IsInternational { get; set; }
    public int? PropertyManagedBy { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public int? FederalTaxClassificationId { get; set; }
    public int? OwnerIdTypeId { get; set; }
    public int? OwnerDocumentId { get; set; }
    public string? DocumentFront { get; set; }
    public string? DocumentBack { get; set; }
    public string? W9 { get; set; }
    public bool? IsActive { get; set; }

    public static ExternalContactResultDto FromRequest(ExternalPropertyContactDto contact) => new()
    {
        EntityTypeId = contact.EntityTypeId,
        ExternalRefNo = contact.ExternalRefNo,
        OwnerTypeId = contact.OwnerTypeId,
        VendorTypeId = contact.VendorTypeId,
        CompanyName = contact.CompanyName,
        DisplayName = contact.DisplayName,
        CompanyEmail = contact.CompanyEmail,
        FirstName = contact.FirstName,
        LastName = contact.LastName,
        PreferredName = contact.PreferredName,
        Address1 = contact.Address1,
        Address2 = contact.Address2,
        City = contact.City,
        State = contact.State,
        Zip = contact.Zip,
        Phone = contact.Phone,
        Extension = contact.Extension,
        Email = contact.Email,
        Notes = contact.Notes,
        IsInternational = contact.IsInternational,
        PropertyManagedBy = contact.PropertyManagedBy,
        DateOfBirth = contact.DateOfBirth,
        FederalTaxClassificationId = contact.FederalTaxClassificationId,
        OwnerIdTypeId = contact.OwnerIdTypeId,
        OwnerDocumentId = contact.OwnerDocumentId,
        DocumentFront = contact.DocumentFront,
        DocumentBack = contact.DocumentBack,
        W9 = contact.W9,
        IsActive = contact.IsActive
    };
}

public class ExternalContactListResponseDto
{
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public List<ExternalContactResponseDto> Contacts { get; set; } = [];
}
