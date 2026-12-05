namespace RentAll.Domain.Models.Accounting;

/// <summary>
/// One transaction from Number's query endpoints (Query/Transaction for cards, Query/ACHTransaction for ACH),
/// as the Number reports show it.
/// </summary>
public class NumberReportTransaction
{
    public long TxId { get; set; }
    /// <summary>"Card" or "ACH".</summary>
    public string Kind { get; set; } = string.Empty;
    public string? TxType { get; set; }
    public string? Status { get; set; }
    public DateTimeOffset? CreatedOn { get; set; }
    public DateTimeOffset? SettledOn { get; set; }
    public DateTimeOffset? ResolvedOn { get; set; }
    public decimal Amount { get; set; }
    public decimal Surcharge { get; set; }
    public bool IsPartialApproval { get; set; }
    /// <summary>The amount authorized on a partial approval (Number sends -1 when none).</summary>
    public decimal? AuthorizedAmount { get; set; }
    public string? AccountHolder { get; set; }
    public string? AccountLast4 { get; set; }
    public string? CardType { get; set; }
    public string? ApprovalCode { get; set; }
    public long ConsentId { get; set; }
    public long BatchNo { get; set; }
    public string? Origin { get; set; }
    public string? RefId { get; set; }
    public string? ReturnReason { get; set; }
}
