namespace RentAll.Api.Dtos.Organizations.Pricings;

public class PricingFeatureResponseDto
{
    public int FeatureTypeId { get; set; }
    public string FeatureCode { get; set; } = string.Empty;
    public string FeatureTypeDescription { get; set; } = string.Empty;
    public decimal MonthlyPrice { get; set; }

    public PricingFeatureResponseDto(PricingFeature feature)
    {
        FeatureTypeId = (int)feature.FeatureTypeId;
        FeatureCode = feature.FeatureCode;
        FeatureTypeDescription = feature.FeatureTypeDescription;
        MonthlyPrice = feature.MonthlyPrice;
    }
}
