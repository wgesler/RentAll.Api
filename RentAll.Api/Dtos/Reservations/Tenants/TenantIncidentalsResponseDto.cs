namespace RentAll.Api.Dtos.Reservations.Tenants;

public class TenantIncidentalsResponseDto
{
    public Guid TenantIncidentalsId { get; set; }
    public Guid ReservationId { get; set; }
    public string? TenantContactName { get; set; }
    public Guid TenantContactId { get; set; }
    public int BillingMethodId { get; set; }
    public int BillingTypeId { get; set; }
    public decimal BillingRate { get; set; }
    public int InvoiceMethodId { get; set; }

    public TenantIncidentalsResponseDto(global::RentAll.Domain.Models.TenantIncidentals t)
    {
        TenantIncidentalsId = t.TenantIncidentalsId;
        ReservationId = t.ReservationId;
        TenantContactId = t.TenantContactId;
        TenantContactName = t.TenantContactName;
        BillingMethodId = (int)t.BillingMethod;
        BillingTypeId = (int)t.BillingType;
        BillingRate = t.BillingRate;
        InvoiceMethodId = (int)t.InvoiceMethod;
    }
}
