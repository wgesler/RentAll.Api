using RentAll.Domain.Enums;

namespace RentAll.Domain.Models;

/// <summary>The monthly price of one feature (FeatureType).</summary>
public class PricingFeature
{
    public FeatureType FeatureTypeId { get; set; }
    public string FeatureCode { get; set; } = string.Empty;
    public string FeatureTypeDescription { get; set; } = string.Empty;
    public decimal MonthlyPrice { get; set; }
}
