using RentAll.Domain.Enums;

namespace RentAll.Domain.Models;

/// <summary>
/// The tenant's rent on a Corporate reservation. When present, the tenant is billed on a separate invoice for this
/// rent plus whatever the reservation marks Tenant Pays (pets, maid service, extra fee lines).
/// </summary>
public class TenantIncidentals
{
    public Guid TenantIncidentalsId { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid ReservationId { get; set; }
    public Guid TenantContactId { get; set; }
    public string? TenantContactName { get; set; }

    public BillingMethod BillingMethod { get; set; }
    public BillingType BillingType { get; set; }
    public decimal BillingRate { get; set; }
    public InvoiceMethod InvoiceMethod { get; set; } = InvoiceMethod.Create;

    public DateTimeOffset CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset ModifiedOn { get; set; }
    public Guid ModifiedBy { get; set; }
}
