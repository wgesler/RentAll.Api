namespace RentAll.Infrastructure.Entities.Organizations;

public class PricingEntity
{
    public Guid OrganizationId { get; set; }
    public int IncludedOffices { get; set; }
    public decimal OfficePrice { get; set; }
    public decimal NegotiatedDiscount { get; set; }
    public decimal? FixedMonthlyFee { get; set; }
}
