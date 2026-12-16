namespace RentAll.Api.Dtos.Organizations.Pricings;

public class PricingUpdateDto
{
    public Guid OrganizationId { get; set; }
    public int IncludedOffices { get; set; }
    public decimal OfficePrice { get; set; }
    public decimal NegotiatedDiscount { get; set; }
    public decimal? FixedMonthlyFee { get; set; }
    public List<PricingFeatureUpdateDto> Features { get; set; } = new();
    public List<PricingMaintenanceTierUpdateDto> MaintenanceTiers { get; set; } = new();
    public List<PricingPropertyTierUpdateDto> PropertyTiers { get; set; } = new();

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OrganizationId == Guid.Empty)
            return (false, "OrganizationId is required");

        if (IncludedOffices < 0)
            return (false, "Included offices can't be negative");

        if (!IsValidPrice(OfficePrice))
            return (false, "Office price must be zero or more, with at most 2 decimals");

        if (decimal.Round(NegotiatedDiscount, 2) != NegotiatedDiscount)
            return (false, "Negotiated discount can have at most 2 decimals");

        if (FixedMonthlyFee.HasValue && !IsValidPrice(FixedMonthlyFee.Value))
            return (false, "Fixed monthly fee must be zero or more, with at most 2 decimals");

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

        if (MaintenanceTiers == null || MaintenanceTiers.Any(t => t == null) || !IsValidTierStarts(MaintenanceTiers.Select(t => t.FromProperties).ToList()))
            return (false, "Maintenance tiers must start at 1 property, and each tier needs its own start");

        if (MaintenanceTiers.Any(t => !IsValidPrice(t.MonthlyPrice)))
            return (false, "Maintenance tier prices must be zero or more, with at most 2 decimals");

        if (PropertyTiers == null || PropertyTiers.Any(t => t == null) || !IsValidTierStarts(PropertyTiers.Select(t => t.FromProperties).ToList()))
            return (false, "Property tiers must start at 1 property, and each tier needs its own start");

        if (PropertyTiers.Any(t => !IsValidPrice(t.PropertyPrice) || !IsValidPrice(t.InactivePropertyPrice)))
            return (false, "Property tier prices must be zero or more, with at most 2 decimals");

        return (true, null);
    }

    public Pricing ToModel()
    {
        return new Pricing
        {
            OrganizationId = OrganizationId,
            IncludedOffices = IncludedOffices,
            OfficePrice = OfficePrice,
            NegotiatedDiscount = NegotiatedDiscount,
            FixedMonthlyFee = FixedMonthlyFee,
            Features = ToFeatureModels(),
            MaintenanceTiers = ToMaintenanceTierModels(),
            PropertyTiers = ToPropertyTierModels()
        };
    }

    private List<PricingFeature> ToFeatureModels()
    {
        return Features.Select(f => new PricingFeature
        {
            FeatureTypeId = (FeatureType)f.FeatureTypeId,
            MonthlyPrice = f.MonthlyPrice
        }).ToList();
    }

    private List<PricingMaintenanceTier> ToMaintenanceTierModels()
    {
        return MaintenanceTiers.Select(t => new PricingMaintenanceTier
        {
            FromProperties = t.FromProperties,
            MonthlyPrice = t.MonthlyPrice
        }).ToList();
    }

    private List<PricingPropertyTier> ToPropertyTierModels()
    {
        return PropertyTiers.Select(t => new PricingPropertyTier
        {
            FromProperties = t.FromProperties,
            PropertyPrice = t.PropertyPrice,
            InactivePropertyPrice = t.InactivePropertyPrice
        }).ToList();
    }

    private static bool IsValidTierStarts(List<int> starts)
    {
        return starts.Count > 0 && starts.Min() == 1 && starts.Distinct().Count() == starts.Count;
    }

    private static bool IsValidPrice(decimal price)
    {
        return price >= 0 && decimal.Round(price, 2) == price;
    }
}
