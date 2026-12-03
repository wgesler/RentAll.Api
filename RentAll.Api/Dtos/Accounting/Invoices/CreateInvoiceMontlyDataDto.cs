namespace RentAll.Api.Dtos.Accounting.Invoices;

public class CreateInvoiceMonthlyDataDto
{
    public string InvoiceCode { get; set; } = string.Empty;
    public Guid ReservationId { get; set; }
    public DateOnly InvoiceDate { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    /// <summary>True: Get Charges for the tenant's invoice (Corporate reservation with Tenant Incidentals).</summary>
    public bool BillTenant { get; set; }
}
