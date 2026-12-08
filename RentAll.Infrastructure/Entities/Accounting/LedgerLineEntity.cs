namespace RentAll.Infrastructure.Entities.Accounting;

public class LedgerLineEntity
{
    public Guid LedgerLineId { get; set; }
    public Guid InvoiceId { get; set; }
    public int LineNumber { get; set; }
    public Guid? ReservationId { get; set; }
    public int CostCodeId { get; set; }
    public int TransactionTypeId { get; set; }
    public decimal Amount { get; set; }
    public decimal? ForeignAmount { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1;
    public int UnitId { get; set; }
    public decimal? Rate { get; set; }
    public decimal? ForeignRate { get; set; }
    public DateOnly LedgerLineDate { get; set; }
    public Guid? PaymentId { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset ModifiedOn { get; set; }
    public Guid ModifiedBy { get; set; }
}
