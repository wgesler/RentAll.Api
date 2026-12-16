namespace RentAll.Api.Dtos.Organizations.Pricings;

public class PricingPropertyTierResponseDto
{
    public int FromProperties { get; set; }
    public decimal PropertyPrice { get; set; }
    public decimal InactivePropertyPrice { get; set; }

    public PricingPropertyTierResponseDto(PricingPropertyTier tier)
    {
        FromProperties = tier.FromProperties;
        PropertyPrice = tier.PropertyPrice;
        InactivePropertyPrice = tier.InactivePropertyPrice;
    }
}
