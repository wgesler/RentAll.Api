namespace RentAll.Domain.Models.PaymentGateways;

/// <summary>One card or ACH transaction as the provider reports it. Status and codes are the provider's own.</summary>
public class PaymentGatewayTransaction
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
