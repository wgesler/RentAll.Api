namespace RentAll.Api.Dtos.PaymentGateways;

public class PaymentLinkResponseDto
{
    public string PaymentUrl { get; set; } = string.Empty;

    public PaymentLinkResponseDto(string paymentUrl)
    {
        PaymentUrl = paymentUrl;
    }
}
