namespace RentAll.Infrastructure.Entities.Organizations;

public class PricingOrganizationEntity
{
    public Guid OrganizationId { get; set; }
    public string OrganizationCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public bool IsDemo { get; set; }
    public int ActiveProperties { get; set; }
    public int InactiveProperties { get; set; }
    public int ActiveOffices { get; set; }
}
