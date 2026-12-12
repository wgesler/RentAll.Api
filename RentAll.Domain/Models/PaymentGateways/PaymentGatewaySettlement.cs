namespace RentAll.Domain.Models.PaymentGateways;

/// <summary>A settlement batch as the provider reports it. Codes are the provider's own.</summary>
public class PaymentGatewaySettlement
{
    public long Id { get; set; }
    public long BatchNo { get; set; }
    public decimal Amount { get; set; }
    public int Records { get; set; }
    public string? Code { get; set; }
    public string? SettleResponse { get; set; }
    public string? BatchOpen { get; set; }
    public string? BatchClose { get; set; }
    public DateTimeOffset? CreatedOn { get; set; }
    public DateTimeOffset? FinishedOn { get; set; }
    public string? CreatedBy { get; set; }
}
