namespace RentAll.Api.Dtos.Reservations.RentHistories;

public class RentHistoryResponseDto
{
    public int RentHistoryId { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid ReservationId { get; set; }
    public decimal Amount { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTimeOffset ModifiedOn { get; set; }
    public Guid ModifiedBy { get; set; }
    public string ModifiedByName { get; set; } = string.Empty;

    public RentHistoryResponseDto(RentHistory rentHistory)
    {
        RentHistoryId = rentHistory.RentHistoryId;
        OrganizationId = rentHistory.OrganizationId;
        ReservationId = rentHistory.ReservationId;
        Amount = rentHistory.Amount;
        StartDate = rentHistory.StartDate;
        EndDate = rentHistory.EndDate;
        CreatedOn = rentHistory.CreatedOn;
        CreatedBy = rentHistory.CreatedBy;
        CreatedByName = rentHistory.CreatedByName;
        ModifiedOn = rentHistory.ModifiedOn;
        ModifiedBy = rentHistory.ModifiedBy;
        ModifiedByName = rentHistory.ModifiedByName;
    }
}
