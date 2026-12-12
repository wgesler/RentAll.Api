namespace RentAll.Api.Dtos.PaymentGateways;

/// <summary>Create a pay-request link for a reservation (payment-link and payment-request-email).</summary>
public class PaymentLinkRequestDto
{
    public Guid ReservationId { get; set; }

    public PaymentLinkRequestDto(Guid reservationId)
    {
        ReservationId = reservationId;
    }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (ReservationId == Guid.Empty)
            return (false, "ReservationId is required");
        return (true, null);
    }
}
