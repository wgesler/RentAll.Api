namespace RentAll.Domain.Models;

/// <summary>Everything the SuperAdmin Pricing page needs: the default pricing, and each organization's pricing, counts and features.</summary>
public class PricingOverview
{
    public Pricing DefaultPricing { get; set; } = new();
    public List<PricingOrganization> Organizations { get; set; } = new();
}
