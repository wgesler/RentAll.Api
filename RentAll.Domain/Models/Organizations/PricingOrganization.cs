using RentAll.Domain.Enums;

namespace RentAll.Domain.Models;

/// <summary>What an organization is priced on: its active properties, active offices and the features it has access to.</summary>
public class PricingOrganization
{
    public Guid OrganizationId { get; set; }
    public string OrganizationCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int ActiveProperties { get; set; }
    public int ActiveOffices { get; set; }
    public List<FeatureType> FeatureTypeIds { get; set; } = new();
}
