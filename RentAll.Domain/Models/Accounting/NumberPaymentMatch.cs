namespace RentAll.Domain.Models.Accounting;

/// <summary>The RentAll payment recorded for a Number transaction, and the invoices it paid.</summary>
public class NumberPaymentMatch
{
    public Guid PaymentId { get; set; }
    public string PaymentCode { get; set; } = string.Empty;
    public DateOnly PaymentDate { get; set; }
    public decimal Amount { get; set; }
    public int NumberTxId { get; set; }
    public bool IsActive { get; set; }
    public string? InvoiceCodes { get; set; }
}
