namespace RentAll.Api.Dtos.Organizations.Pricings;

public class PricingMaintenanceTierResponseDto
{
    public int FromProperties { get; set; }
    public decimal MonthlyPrice { get; set; }

    public PricingMaintenanceTierResponseDto(PricingMaintenanceTier tier)
    {
        FromProperties = tier.FromProperties;
        MonthlyPrice = tier.MonthlyPrice;
    }
}
