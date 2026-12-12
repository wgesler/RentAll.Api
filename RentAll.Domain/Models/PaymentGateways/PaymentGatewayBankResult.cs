namespace RentAll.Domain.Models.PaymentGateways;

/// <summary>The provider's answer to saving a bank account. BankId is the provider's token for debiting it.</summary>
public class PaymentGatewayBankResult
{
    public bool FunctionOk { get; set; }
    public bool TxApproved { get; set; }
    public long BankId { get; set; }
    public long TxId { get; set; }
    public int ErrCode { get; set; }
    public string? ErrMsg { get; set; }
    public string? RespMsg { get; set; }
    public bool Saved => FunctionOk && BankId > 0;
}
