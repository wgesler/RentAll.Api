using RentAll.Api.Dtos.Contacts;

namespace RentAll.Api.Dtos.Properties.Properties;

public class ExternalOwnerBatchItemResultDto
{
    public int Index { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? ExternalRefNo { get; set; }
    public string? ContactCode { get; set; }
    public bool Success { get; set; }
    public bool Updated { get; set; }
    public string? ErrorMessage { get; set; }
    public ExternalOwnerResultDto? Owner { get; set; }
}

// The owner as the client sent it, without bank, card or SSN/EIN data.
public class ExternalOwnerResultDto
{
    public string? ExternalRefNo { get; set; }
    public int? OwnerTypeId { get; set; }
    public string? CompanyName { get; set; }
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
    public int? VendorTypeId { get; set; }
    public bool? IsActive { get; set; }

    public static ExternalOwnerResultDto FromRequest(ExternalPropertyContactDto owner) => new()
    {
        ExternalRefNo = owner.ExternalRefNo,
        OwnerTypeId = owner.OwnerTypeId,
        CompanyName = owner.CompanyName,
        FirstName = owner.FirstName,
        LastName = owner.LastName,
        PreferredName = owner.PreferredName,
        Address1 = owner.Address1,
        Address2 = owner.Address2,
        City = owner.City,
        State = owner.State,
        Zip = owner.Zip,
        Phone = owner.Phone,
        Extension = owner.Extension,
        Email = owner.Email,
        Notes = owner.Notes,
        IsInternational = owner.IsInternational,
        PropertyManagedBy = owner.PropertyManagedBy,
        DateOfBirth = owner.DateOfBirth,
        FederalTaxClassificationId = owner.FederalTaxClassificationId,
        OwnerIdTypeId = owner.OwnerIdTypeId,
        OwnerDocumentId = owner.OwnerDocumentId,
        DocumentFront = owner.DocumentFront,
        DocumentBack = owner.DocumentBack,
        W9 = owner.W9,
        VendorTypeId = owner.VendorTypeId,
        IsActive = owner.IsActive
    };
}

public class ExternalOwnerBatchResponseDto
{
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public List<ExternalOwnerBatchItemResultDto> Results { get; set; } = [];
}

public class ExternalOwnerListResponseDto
{
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public List<ExternalContactResponseDto> Owners { get; set; } = [];
}
