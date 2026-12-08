namespace RentAll.Api.Dtos.Accounting.LedgerLines;

public class LedgerLineResponseDto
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
    public decimal Quantity { get; set; }
    public int UnitId { get; set; }
    public decimal? Rate { get; set; }
    public decimal? ForeignRate { get; set; }
    public DateOnly LedgerLineDate { get; set; }
    public Guid? PaymentId { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset ModifiedOn { get; set; }
    public Guid ModifiedBy { get; set; }

    public LedgerLineResponseDto(LedgerLine ledgerLine)
    {
        LedgerLineId = ledgerLine.LedgerLineId;
        InvoiceId = ledgerLine.InvoiceId;
        LineNumber = ledgerLine.LineNumber;
        ReservationId = ledgerLine.ReservationId;
        CostCodeId = ledgerLine.CostCodeId;
        TransactionTypeId = (int)ledgerLine.TransactionType;
        Amount = ledgerLine.Amount;
        ForeignAmount = ledgerLine.ForeignAmount;
        Description = ledgerLine.Description;
        Quantity = ledgerLine.Quantity;
        UnitId = (int)ledgerLine.Unit;
        Rate = ledgerLine.Rate;
        ForeignRate = ledgerLine.ForeignRate;
        LedgerLineDate = ledgerLine.LedgerLineDate;
        PaymentId = ledgerLine.PaymentId;
        CreatedOn = ledgerLine.CreatedOn;
        CreatedBy = ledgerLine.CreatedBy;
        ModifiedOn = ledgerLine.ModifiedOn;
        ModifiedBy = ledgerLine.ModifiedBy;
    }
}
