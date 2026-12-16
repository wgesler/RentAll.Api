using RentAll.Domain.Enums;

namespace RentAll.Domain.Models;

/// <summary>What an organization is priced on: its active and inactive properties, active offices and the features it has access to, with its own pricing or the default.</summary>
public class PricingOrganization
{
    public Guid OrganizationId { get; set; }
    public string OrganizationCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public bool IsDemo { get; set; }
    public int ActiveProperties { get; set; }
    public int InactiveProperties { get; set; }
    public int ActiveOffices { get; set; }
    public List<FeatureType> FeatureTypeIds { get; set; } = new();
    public Pricing Pricing { get; set; } = new();
}
