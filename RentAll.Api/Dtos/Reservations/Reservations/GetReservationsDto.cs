namespace RentAll.Api.Dtos.Reservations.Reservations;

public class GetReservationsDto
{
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (StartDate.HasValue && EndDate.HasValue && EndDate.Value < StartDate.Value)
            return (false, "End date must be on or after the start date.");

        return (true, null);
    }
}
