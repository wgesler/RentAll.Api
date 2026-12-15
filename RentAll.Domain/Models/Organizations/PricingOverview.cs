namespace RentAll.Domain.Models;

/// <summary>Everything the SuperAdmin Pricing page needs: the rules, the feature prices and each organization's counts and features.</summary>
public class PricingOverview
{
    public Pricing Pricing { get; set; } = new();
    public List<PricingFeature> Features { get; set; } = new();
    public List<PricingOrganization> Organizations { get; set; } = new();
}
