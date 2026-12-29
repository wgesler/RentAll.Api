namespace RentAll.Domain.Constants;

public static class PaymentGatewayConstants
{
    /// <summary>What the user sees when a payment setting is missing. The setting's name goes in the inner exception, so it is still in the log.</summary>
    public const string SetupErrorMessage = "The payment service is not set up correctly. Please contact your administrator.";
}
