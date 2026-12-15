namespace RentAll.Infrastructure.Entities.Organizations;

public class PricingEntity
{
    public int PricingId { get; set; }
    public int IncludedProperties { get; set; }
    public decimal PropertyPrice { get; set; }
    public int IncludedOffices { get; set; }
    public decimal OfficePrice { get; set; }
}
