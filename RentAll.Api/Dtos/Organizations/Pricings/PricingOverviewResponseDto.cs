namespace RentAll.Api.Dtos.Organizations.Pricings;

public class PricingOverviewResponseDto
{
    public PricingResponseDto DefaultPricing { get; set; }
    public List<PricingOrganizationResponseDto> Organizations { get; set; } = new();

    public PricingOverviewResponseDto(PricingOverview overview)
    {
        DefaultPricing = new PricingResponseDto(overview.DefaultPricing);
        Organizations = overview.Organizations.Select(o => new PricingOrganizationResponseDto(o)).ToList();
    }
}
