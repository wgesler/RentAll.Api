namespace RentAll.Api.Dtos.Reservations.Reservations;

public class SecurityDepositPaymentProcessedRequestDto
{
    public bool PaymentProcessed { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        return (true, null);
    }
}
