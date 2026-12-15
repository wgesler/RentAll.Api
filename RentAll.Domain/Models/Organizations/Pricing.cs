namespace RentAll.Domain.Models;

/// <summary>SuperAdmin pricing rules: properties and offices included in the subscription, and the monthly price of each one over that.</summary>
public class Pricing
{
    public int IncludedProperties { get; set; }
    public decimal PropertyPrice { get; set; }
    public int IncludedOffices { get; set; }
    public decimal OfficePrice { get; set; }
}
