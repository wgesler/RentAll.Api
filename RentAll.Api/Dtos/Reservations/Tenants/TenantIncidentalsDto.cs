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

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (TenantContactId == Guid.Empty)
            return (false, "A tenant contact is required");

        if (!Enum.IsDefined(typeof(BillingMethod), BillingMethodId))
            return (false, $"Invalid BillingMethodId value: {BillingMethodId}");

        if (!Enum.IsDefined(typeof(BillingType), BillingTypeId))
            return (false, $"Invalid BillingTypeId value: {BillingTypeId}");

        if (!Enum.IsDefined(typeof(InvoiceMethod), InvoiceMethodId))
            return (false, $"Invalid InvoiceMethodId value: {InvoiceMethodId}");

        if (BillingRate < 0)
            return (false, "BillingRate cannot be negative");

        return (true, null);
    }
}
