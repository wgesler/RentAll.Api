namespace RentAll.Domain.Models.Accounting;

/// <summary>A settlement batch from Number's Query/BatchLog.</summary>
public class NumberBatchLog
{
    public long Id { get; set; }
    public long BatchNo { get; set; }
    public decimal Amount { get; set; }
    public int Records { get; set; }
    /// <summary>Number's batch code (the sample shows "A"; the docs don't define the codes).</summary>
    public string? Code { get; set; }
    public string? SettleResponse { get; set; }
    public string? BatchOpen { get; set; }
    public string? BatchClose { get; set; }
    public DateTimeOffset? CreatedOn { get; set; }
    public DateTimeOffset? FinishedOn { get; set; }
    public string? CreatedBy { get; set; }
}
