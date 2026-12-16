namespace RentAll.Domain.Models;

/// <summary>The flat monthly price of Inspections/Maintenance (Management) by active properties. The tier runs from FromProperties up to the next tier's start.</summary>
public class PricingMaintenanceTier
{
    public int FromProperties { get; set; }
    public decimal MonthlyPrice { get; set; }
}
