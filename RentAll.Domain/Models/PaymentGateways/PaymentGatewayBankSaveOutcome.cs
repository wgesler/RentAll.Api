namespace RentAll.Domain.Models.PaymentGateways;

/// <summary>What happened when the payer saved a bank account on the pay page.</summary>
public class PaymentGatewayBankSaveOutcome
{
    /// <summary>The provider's answer when it did not save the account.</summary>
    public PaymentGatewayBankResult? Result { get; set; }
    /// <summary>The contact bank account saved, when it was.</summary>
    public ContactBank? SavedBank { get; set; }
}
