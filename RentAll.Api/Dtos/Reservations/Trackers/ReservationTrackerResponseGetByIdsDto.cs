namespace RentAll.Api.Dtos.Reservations.Trackers;

public class ReservationTrackerResponseGetByIdsDto
{
    public List<Guid> ReservationIds { get; set; } = new();

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (ReservationIds == null)
            return (false, "Please select at least one reservation.");

        if (ReservationIds.Any(id => id == Guid.Empty))
            return (false, "Please select valid reservations.");

        return (true, null);
    }
}

public class ReservationTrackerResponseGetByIdsResponseDto
{
    public List<ReservationTrackerResponseResponseDto> Responses { get; set; } = new();
    public List<ReservationTrackerResponseOptionResponseDto> Options { get; set; } = new();
}
