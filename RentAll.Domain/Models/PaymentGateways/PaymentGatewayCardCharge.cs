namespace RentAll.Domain.Models.PaymentGateways;

/// <summary>A charge against a saved card.</summary>
public class PaymentGatewayCardCharge
{
    public long CardId { get; set; }
    public decimal Amount { get; set; }
    public string? ServiceDescription { get; set; }
    public string? ClientRefId { get; set; }
    public string? ReferenceGuid { get; set; }
    public string? User { get; set; }
}
