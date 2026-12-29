using ClosedDateModel = RentAll.Domain.Models.ClosedDate;

namespace RentAll.Api.Dtos.Accounting.ClosedDate;

public class UpdateClosedDateDto
{
    public int ClosedDateId { get; set; }
    public int OfficeId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int PostingStatusId { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid(string currentOffices)
    {
        if (ClosedDateId <= 0)
            return (false, "Closed date is required.");

        if (OfficeId <= 0)
            return (false, "Office is required.");

        if (!currentOffices.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == OfficeId))
            return (false, "You do not have access to this office. Please contact your administrator.");

        if (StartDate == default)
            return (false, "Start date is required.");

        if (EndDate == default)
            return (false, "End date is required.");

        if (StartDate > EndDate)
            return (false, "Start date must be on or before end date.");

        if (!Enum.IsDefined(typeof(PostingStatus), PostingStatusId))
            return (false, "Please select soft close or hard close.");

        return (true, null);
    }

    public ClosedDateModel ToModel(Guid organizationId)
    {
        return new ClosedDateModel
        {
            ClosedDateId = ClosedDateId,
            OrganizationId = organizationId,
            OfficeId = OfficeId,
            StartDate = StartDate,
            EndDate = EndDate,
            PostingStatusId = (PostingStatus)PostingStatusId
        };
    }
}
