namespace RentAll.Domain.Models.PaymentGateways;

/// <summary>What happened when a saved card or bank account was charged.</summary>
public class PaymentGatewayChargeOutcome
{
    /// <summary>Set when the charge was not attempted: the request can't be completed (nothing was charged).</summary>
    public string? ErrorMessage { get; set; }
    public PaymentGatewayChargeResult? Result { get; set; }
    public decimal RequestedAmount { get; set; }
    public decimal ApprovedAmount { get; set; }
    public string? Label { get; set; }
    public Payment? Payment { get; set; }
    public string? Message { get; set; }
    /// <summary>Card charges only: the surcharge plan the charge was built from.</summary>
    public CardSurchargePlan? Plan { get; set; }

    public static PaymentGatewayChargeOutcome Error(string errorMessage) => new() { ErrorMessage = errorMessage };
}
