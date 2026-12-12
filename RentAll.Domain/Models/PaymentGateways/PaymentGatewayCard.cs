namespace RentAll.Domain.Models.PaymentGateways;

/// <summary>A card saved with the provider. Id is the provider's token for charging it.</summary>
public class PaymentGatewayCard
{
    public long Id { get; set; }
    public bool IsEnabled { get; set; }
    public string? CustomerRefId { get; set; }
    public string? ReferenceGuid { get; set; }
    public string? LastFour { get; set; }
    /// <summary>The provider's own card type code.</summary>
    public string? CardType { get; set; }
    /// <summary>As the provider returns it.</summary>
    public string? ExpDate { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
}
