namespace RentAll.Api.Dtos.Organizations.Pricings;

public class PricingResponseDto
{
    public int IncludedProperties { get; set; }
    public decimal PropertyPrice { get; set; }
    public int IncludedOffices { get; set; }
    public decimal OfficePrice { get; set; }
    public List<PricingFeatureResponseDto> Features { get; set; } = new();
    public List<PricingOrganizationResponseDto> Organizations { get; set; } = new();

    public PricingResponseDto(PricingOverview overview)
    {
        IncludedProperties = overview.Pricing.IncludedProperties;
        PropertyPrice = overview.Pricing.PropertyPrice;
        IncludedOffices = overview.Pricing.IncludedOffices;
        OfficePrice = overview.Pricing.OfficePrice;
        Features = overview.Features.Select(f => new PricingFeatureResponseDto(f)).ToList();
        Organizations = overview.Organizations.Select(o => new PricingOrganizationResponseDto(o)).ToList();
    }
}
