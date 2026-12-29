namespace RentAll.Api.Dtos.Reservations.RentHistories;

public class ApplyReservationRentChangeDto
{
    public Guid ReservationId { get; set; }
    public decimal NewAmount { get; set; }
    public DateOnly EffectiveDate { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (ReservationId == Guid.Empty)
            return (false, "Reservation is required.");

        if (NewAmount <= 0)
            return (false, "Rent amount must be greater than zero.");

        return (true, null);
    }
}
