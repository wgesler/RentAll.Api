namespace RentAll.Api.Dtos.Organizations.Pricings;

public class PricingUpdateDto
{
    public int IncludedProperties { get; set; }
    public decimal PropertyPrice { get; set; }
    public int IncludedOffices { get; set; }
    public decimal OfficePrice { get; set; }
    public List<PricingFeatureUpdateDto> Features { get; set; } = new();

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (IncludedProperties < 0)
            return (false, "Included properties can't be negative");

        if (IncludedOffices < 0)
            return (false, "Included offices can't be negative");

        if (!IsValidPrice(PropertyPrice))
            return (false, "Property price must be zero or more, with at most 2 decimals");

        if (!IsValidPrice(OfficePrice))
            return (false, "Office price must be zero or more, with at most 2 decimals");

        if (Features == null)
            return (false, "Features are required");

        foreach (var feature in Features)
        {
            if (feature == null)
                return (false, "Feature price is required");

            if (!Enum.IsDefined(typeof(FeatureType), feature.FeatureTypeId))
                return (false, $"Invalid FeatureTypeId value: {feature.FeatureTypeId}");

            if (!IsValidPrice(feature.MonthlyPrice))
                return (false, $"Feature {feature.FeatureTypeId} price must be zero or more, with at most 2 decimals");
        }

        if (Features.Select(f => f.FeatureTypeId).Distinct().Count() != Features.Count)
            return (false, "Each feature can only be priced once");

        return (true, null);
    }

    public Pricing ToModel()
    {
        return new Pricing
        {
            IncludedProperties = IncludedProperties,
            PropertyPrice = PropertyPrice,
            IncludedOffices = IncludedOffices,
            OfficePrice = OfficePrice
        };
    }

    public List<PricingFeature> ToFeatureModels()
    {
        return Features.Select(f => new PricingFeature
        {
            FeatureTypeId = (FeatureType)f.FeatureTypeId,
            MonthlyPrice = f.MonthlyPrice
        }).ToList();
    }

    private static bool IsValidPrice(decimal price)
    {
        return price >= 0 && decimal.Round(price, 2) == price;
    }
}
