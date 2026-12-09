namespace RentAll.Api.Dtos.Accounting.LedgerLines;

public class UpdateLedgerLineDto
{
    public Guid LedgerLineId { get; set; }
    public Guid InvoiceId { get; set; }
    public int LineNumber { get; set; }
    public Guid? ReservationId { get; set; }
    public int CostCodeId { get; set; }
    public decimal Amount { get; set; }
    public decimal? ForeignAmount { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal? Quantity { get; set; }
    public int? UnitId { get; set; }
    public decimal? Rate { get; set; }
    public decimal? ForeignRate { get; set; }
    public DateOnly LedgerLineDate { get; set; }
    public Guid? PaymentId { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (InvoiceId == Guid.Empty)
            return (false, "InvoiceId is required");

        if (CostCodeId <= 0)
            return (false, "CostCodeId is required");
        if (string.IsNullOrWhiteSpace(Description))
            return (false, "Description is required");
        if (LedgerLineDate == default)
            return (false, "LedgerLineDate is required");
        if (Quantity is <= 0)
            return (false, "Quantity must be greater than zero");
        if (UnitId.HasValue && !Enum.IsDefined(typeof(LedgerLineUnit), UnitId.Value))
            return (false, $"Invalid UnitId value: {UnitId.Value}");

        return (true, null);
    }

    public LedgerLine ToModel(Guid currentUser)
    {
        return new LedgerLine
        {
            LedgerLineId = LedgerLineId,
            InvoiceId = InvoiceId,
            LineNumber = LineNumber,
            ReservationId = ReservationId,
            CostCodeId = CostCodeId,
            Amount = Amount,
            Description = Description.Trim(),
            Quantity = Quantity ?? 1,
            Unit = (LedgerLineUnit)(UnitId ?? 0),
            Rate = Rate,
            ForeignAmount = ForeignAmount,
            ForeignRate = ForeignRate,
            LedgerLineDate = LedgerLineDate,
            PaymentId = PaymentId,
            ModifiedBy = currentUser
        };
    }
}
