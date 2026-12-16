using RentAll.Domain.Enums;

namespace RentAll.Domain.Models;

/// <summary>A prospective client's Get Started form: the organization's business details, logo, the features it wants, and its property and office counts.</summary>
public class ClientRequest
{
    public Guid ClientRequestId { get; set; }
    public ClientRequestStatus ClientRequestStatus { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public OrganizationType OrganizationType { get; set; } = OrganizationType.PropertyManagement;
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
    public List<FeatureType> FeatureTypes { get; set; } = new();
    public DateTimeOffset CreatedOn { get; set; }
    public DateTimeOffset ModifiedOn { get; set; }
    public Guid ModifiedBy { get; set; }
}
