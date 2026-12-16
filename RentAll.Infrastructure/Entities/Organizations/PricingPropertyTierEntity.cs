namespace RentAll.Infrastructure.Entities.Organizations;

public class PricingPropertyTierEntity
{
    public int FromProperties { get; set; }
    public decimal PropertyPrice { get; set; }
    public decimal InactivePropertyPrice { get; set; }
}
