namespace RentAll.Api.Dtos.Reservations.Tenants;

public class TenantIncidentalsDto
{
    public Guid TenantContactId { get; set; }
    public int BillingMethodId { get; set; }
    public int BillingTypeId { get; set; }
    public decimal BillingRate { get; set; }
    public int InvoiceMethodId { get; set; }

    public global::RentAll.Domain.Models.TenantIncidentals ToModel(Guid reservationId, Guid organizationId)
    {
        return new global::RentAll.Domain.Models.TenantIncidentals
        {
            OrganizationId = organizationId,
            ReservationId = reservationId,
            TenantContactId = TenantContactId,
            BillingMethod = (BillingMethod)BillingMethodId,
            BillingType = (BillingType)BillingTypeId,
            BillingRate = Math.Round(BillingRate, 2),
            InvoiceMethod = (InvoiceMethod)InvoiceMethodId
        };
    }
}
