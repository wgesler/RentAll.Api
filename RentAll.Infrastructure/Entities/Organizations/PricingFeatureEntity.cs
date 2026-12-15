namespace RentAll.Infrastructure.Entities.Organizations;

public class PricingFeatureEntity
{
    public int FeatureTypeId { get; set; }
    public string FeatureCode { get; set; } = string.Empty;
    public string FeatureTypeDescription { get; set; } = string.Empty;
    public decimal MonthlyPrice { get; set; }
}
