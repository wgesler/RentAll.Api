namespace RentAll.Api.Dtos.Reservations.RentHistories;

public class CreateRentHistoryDto
{
    public Guid ReservationId { get; set; }
    public decimal Amount { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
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
            OrganizationId = organizationId,
            ReservationId = ReservationId,
            Amount = Amount,
            StartDate = StartDate,
            EndDate = EndDate,
            CreatedBy = currentUser,
            ModifiedBy = currentUser
        };
    }
}
