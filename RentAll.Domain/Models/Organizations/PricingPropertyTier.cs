namespace RentAll.Domain.Models;

/// <summary>The monthly price of each active property, and of each inactive property, inside the tier. Active and inactive properties are counted separately. The tier runs from FromProperties up to the next tier's start.</summary>
public class PricingPropertyTier
{
    public int FromProperties { get; set; }
    public decimal PropertyPrice { get; set; }
    public decimal InactivePropertyPrice { get; set; }
}
