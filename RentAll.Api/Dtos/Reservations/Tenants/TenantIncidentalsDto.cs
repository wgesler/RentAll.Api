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
            return (false, "Tenant contact is required.");

        if (!Enum.IsDefined(typeof(BillingMethod), BillingMethodId))
            return (false, "Please select a valid billing method.");

        if (!Enum.IsDefined(typeof(BillingType), BillingTypeId))
            return (false, "Please select a valid billing type.");

        if (!Enum.IsDefined(typeof(InvoiceMethod), InvoiceMethodId))
            return (false, "Please select a valid invoice method.");

        if (BillingRate < 0)
            return (false, "Billing rate cannot be negative.");

        return (true, null);
    }
}
