namespace RentAll.Infrastructure.Entities.Reservations;

public class TenantIncidentalsEntity
{
    public Guid TenantIncidentalsId { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid ReservationId { get; set; }
    public Guid TenantContactId { get; set; }
    public string? TenantContactName { get; set; }
    public int BillingMethodId { get; set; }
    public int BillingTypeId { get; set; }
    public decimal BillingRate { get; set; }
    public int InvoiceMethodId { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset ModifiedOn { get; set; }
    public Guid ModifiedBy { get; set; }
}
