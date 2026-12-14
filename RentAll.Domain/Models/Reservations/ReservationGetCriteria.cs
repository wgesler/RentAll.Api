namespace RentAll.Domain.Models;

public class ReservationGetCriteria
{
    public Guid OrganizationId { get; set; }
    public string Offices { get; set; } = string.Empty;
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
}
