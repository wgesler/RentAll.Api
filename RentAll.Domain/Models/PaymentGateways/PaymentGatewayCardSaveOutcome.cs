namespace RentAll.Domain.Models.PaymentGateways;

/// <summary>What happened when a card the payer saved with the provider was confirmed and kept on file.</summary>
public class PaymentGatewayCardSaveOutcome
{
    /// <summary>200 when handled (saved, or the card is disabled); 400 when it could not be verified or does not match.</summary>
    public int StatusCode { get; set; } = 200;
    public string? Message { get; set; }
    /// <summary>The card as the provider reported it (null when the provider has no such card).</summary>
    public PaymentGatewayCard? Card { get; set; }
    /// <summary>The contact card it was saved as, when it was.</summary>
    public int? ContactCardId { get; set; }
}
