namespace RentAll.Domain.Models.PaymentGateways;

/// <summary>The provider's answer to a card or bank charge. Codes and messages are the provider's own.</summary>
public class PaymentGatewayChargeResult
{
    public bool Approved { get; set; }
    /// <summary>The call itself worked (false: the provider could not process the request at all).</summary>
    public bool FunctionOk { get; set; }
    public long TxId { get; set; }
    public string? TxnCode { get; set; }
    public string? Message { get; set; }
    public string? ErrMsg { get; set; }
    public string? RespMsg { get; set; }
    public int ErrCode { get; set; }
    public bool IsPartialApproval { get; set; }
    public decimal ApprovedTotal { get; set; }
    public decimal AuthorizedAmount { get; set; }
    public string? AvsResult { get; set; }
    public string? CvvResult { get; set; }
}
