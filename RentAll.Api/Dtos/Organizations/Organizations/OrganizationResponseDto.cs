using RentAll.Domain.Models.Common;

namespace RentAll.Api.Dtos.Organizations.Organizations;

public class OrganizationResponseDto
{
    public Guid OrganizationId { get; set; }
    public string OrganizationCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public int OrganizationTypeId { get; set; }
    public string Address1 { get; set; } = string.Empty;
    public string? Address2 { get; set; }
    public string? Suite { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Zip { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? Fax { get; set; }
    public string? ContactName { get; set; }
    public string? ContactEmail { get; set; }
    public string? Website { get; set; }
    public string Domain { get; set; } = string.Empty;
    public string? LogoPath { get; set; }
    public FileDetails? FileDetails { get; set; }
    public bool IsInternational { get; set; }
    public int CurrentInvoiceNo { get; set; }
    public string? SendGridName { get; set; }
    public string? SuffixKeyName { get; set; }
    public bool IsActive { get; set; }
    public bool IsDemo { get; set; }
    public bool SingleOffice { get; set; }
    public List<CodeSequenceResponseDto> CodeSequences { get; set; } = [];

    public OrganizationResponseDto(Organization org)
    {
        OrganizationId = org.OrganizationId;
        OrganizationCode = org.OrganizationCode;
        Name = org.Name;
        DisplayName = org.DisplayName;
        OrganizationTypeId = (int)org.OrganizationType;
        Address1 = org.Address1;
        Address2 = org.Address2;
        Suite = org.Suite;
        City = org.City;
        State = org.State;
        Zip = org.Zip;
        Phone = org.Phone;
        Fax = org.Fax;
        ContactName = org.ContactName;
        ContactEmail = org.ContactEmail;
        Website = org.Website;
        Domain = org.Domain;
        LogoPath = org.LogoPath;
        FileDetails = org.FileDetails;
        IsInternational = org.IsInternational;
        CurrentInvoiceNo = org.CurrentInvoiceNo;
        SendGridName = org.SendGridName;
        SuffixKeyName = org.SuffixKeyName;
        IsActive = org.IsActive;
        IsDemo = org.IsDemo;
        SingleOffice = org.SingleOffice;
    }
}
