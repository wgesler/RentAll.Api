using RentAll.Domain.Models.Accounting;

namespace RentAll.Domain.Models.PaymentGateways;

/// <summary>A gateway transaction and the RentAll payment recorded for it (null when RentAll has none).</summary>
public class PaymentGatewayTransactionMatch
{
    public PaymentGatewayTransaction Transaction { get; set; } = new();
    public NumberPaymentMatch? Payment { get; set; }
}
