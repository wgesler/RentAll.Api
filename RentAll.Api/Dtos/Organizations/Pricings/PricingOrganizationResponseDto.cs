namespace RentAll.Api.Dtos.Organizations.Pricings;

public class PricingOrganizationResponseDto
{
    public Guid OrganizationId { get; set; }
    public string OrganizationCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public bool IsDemo { get; set; }
    public int ActiveProperties { get; set; }
    public int InactiveProperties { get; set; }
    public int ActiveOffices { get; set; }
    public List<int> FeatureTypeIds { get; set; } = new();
    public PricingResponseDto Pricing { get; set; }

    public PricingOrganizationResponseDto(PricingOrganization organization)
    {
        OrganizationId = organization.OrganizationId;
        OrganizationCode = organization.OrganizationCode;
        Name = organization.Name;
        DisplayName = organization.DisplayName;
        IsDemo = organization.IsDemo;
        ActiveProperties = organization.ActiveProperties;
        InactiveProperties = organization.InactiveProperties;
        ActiveOffices = organization.ActiveOffices;
        FeatureTypeIds = organization.FeatureTypeIds.Select(f => (int)f).ToList();
        Pricing = new PricingResponseDto(organization.Pricing);
    }
}
