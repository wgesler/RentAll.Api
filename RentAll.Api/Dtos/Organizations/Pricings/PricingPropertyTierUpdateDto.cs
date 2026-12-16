namespace RentAll.Api.Dtos.Organizations.Pricings;

public class PricingPropertyTierUpdateDto
{
    public int FromProperties { get; set; }
    public decimal PropertyPrice { get; set; }
    public decimal InactivePropertyPrice { get; set; }
}
