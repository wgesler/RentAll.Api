namespace RentAll.Infrastructure.Entities.Organizations;

public class ClientRequestEntity
{
    public Guid ClientRequestId { get; set; }
    public int ClientRequestStatusId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public int OrganizationTypeId { get; set; }
    public string Address1 { get; set; } = string.Empty;
    public string? Address2 { get; set; }
    public string? Suite { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Zip { get; set; }
    public bool IsInternational { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? Fax { get; set; }
    public string ContactFirstName { get; set; } = string.Empty;
    public string ContactLastName { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public string Website { get; set; } = string.Empty;
    public string? LogoPath { get; set; }
    public int PropertyCount { get; set; }
    public int OfficeCount { get; set; }
    public Guid? OrganizationId { get; set; }
    public string? FeatureTypeIds { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public DateTimeOffset ModifiedOn { get; set; }
    public Guid ModifiedBy { get; set; }
}
