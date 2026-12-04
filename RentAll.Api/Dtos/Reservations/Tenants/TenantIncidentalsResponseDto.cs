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
    /// <summary>The tenant has a card saved with Number (Charge Card on File for the tenant's invoices).</summary>
    public bool HasNumberCardOnFile { get; set; }
    /// <summary>The tenant has a bank account saved with Number (ACH Debit for the tenant's invoices).</summary>
    public bool HasNumberBankOnFile { get; set; }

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
