namespace RentAll.Api.Dtos.Organizations.Pricings;

public class PricingResponseDto
{
    public Guid OrganizationId { get; set; }
    public int IncludedOffices { get; set; }
    public decimal OfficePrice { get; set; }
    public decimal NegotiatedDiscount { get; set; }
    public decimal? FixedMonthlyFee { get; set; }
    public List<PricingFeatureResponseDto> Features { get; set; } = new();
    public List<PricingMaintenanceTierResponseDto> MaintenanceTiers { get; set; } = new();
    public List<PricingPropertyTierResponseDto> PropertyTiers { get; set; } = new();

    public PricingResponseDto(Pricing pricing)
    {
        OrganizationId = pricing.OrganizationId;
        IncludedOffices = pricing.IncludedOffices;
        OfficePrice = pricing.OfficePrice;
        NegotiatedDiscount = pricing.NegotiatedDiscount;
        FixedMonthlyFee = pricing.FixedMonthlyFee;
        Features = pricing.Features.Select(f => new PricingFeatureResponseDto(f)).ToList();
        MaintenanceTiers = pricing.MaintenanceTiers.Select(t => new PricingMaintenanceTierResponseDto(t)).ToList();
        PropertyTiers = pricing.PropertyTiers.Select(t => new PricingPropertyTierResponseDto(t)).ToList();
    }
}
