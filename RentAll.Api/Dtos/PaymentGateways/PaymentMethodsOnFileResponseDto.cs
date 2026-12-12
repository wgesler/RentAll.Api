namespace RentAll.Api.Dtos.PaymentGateways;

/// <summary>Whether the payer has a card and a bank account saved with the office's payment gateway.</summary>
public class PaymentMethodsOnFileResponseDto
{
    public bool HasCardOnFile { get; set; }
    public bool HasBankOnFile { get; set; }

    public PaymentMethodsOnFileResponseDto(bool hasCardOnFile, bool hasBankOnFile)
    {
        HasCardOnFile = hasCardOnFile;
        HasBankOnFile = hasBankOnFile;
    }
}
