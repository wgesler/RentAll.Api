namespace RentAll.Domain.Models;

public class InvoiceMonthlyData
{
    public string InvoiceCode { get; set; } = string.Empty;
    public Guid ReservationId { get; set; }
    public List<LedgerLine> LedgerLines { get; set; } = new List<LedgerLine>();
    /// <summary>Set when the lines are the tenant's (Tenant Incidentals): the invoice goes to this contact.</summary>
    public Guid? BillToContactId { get; set; }
    public string? BillToContactName { get; set; }
}
