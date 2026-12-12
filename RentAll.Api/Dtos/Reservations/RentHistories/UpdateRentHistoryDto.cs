namespace RentAll.Api.Dtos.Reservations.RentHistories;

public class UpdateRentHistoryDto
{
    public int RentHistoryId { get; set; }
    public Guid ReservationId { get; set; }
    public decimal Amount { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (RentHistoryId <= 0)
            return (false, "RentHistoryId is required");

        if (ReservationId == Guid.Empty)
            return (false, "ReservationId is required");

        if (Amount <= 0)
            return (false, "Amount must be greater than zero");

        if (StartDate > EndDate)
            return (false, "StartDate must be on or before EndDate");

        return (true, null);
    }

    public RentHistory ToModel(Guid organizationId, Guid currentUser)
    {
        return new RentHistory
        {
            RentHistoryId = RentHistoryId,
            OrganizationId = organizationId,
            ReservationId = ReservationId,
            Amount = Amount,
            StartDate = StartDate,
            EndDate = EndDate,
            ModifiedBy = currentUser
        };
    }
}
