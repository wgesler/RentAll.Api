namespace RentAll.Domain.Models;

/// <summary>One organization's pricing (the system organization's is the default): feature prices, tiers, offices included in the subscription, the monthly price of each office over that, and the negotiated monthly discount (a negative amount lowers the price), or a fixed monthly fee (0 = none) that the discount is worked out from.</summary>
public class Pricing
{
    public Guid OrganizationId { get; set; }
    public int IncludedOffices { get; set; }
    public decimal OfficePrice { get; set; }
    public decimal NegotiatedDiscount { get; set; }
    public decimal FixedMonthlyFee { get; set; }
    public List<PricingFeature> Features { get; set; } = new();
    public List<PricingMaintenanceTier> MaintenanceTiers { get; set; } = new();
    public List<PricingPropertyTier> PropertyTiers { get; set; } = new();
}
