namespace RentAll.Api.Dtos.Accounting.JournalEntries;

public class CloseAccountingPeriodDto
{
    public int OfficeId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int PostingStatusId { get; set; }
    public List<Guid> JournalEntryIds { get; set; } = new();

    public (bool IsValid, string? ErrorMessage) IsValid(string currentOffices)
    {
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

        if (PostingStatusId != (int)PostingStatus.SoftClosed && PostingStatusId != (int)PostingStatus.HardClosed)
            return (false, "Please select soft close or hard close.");

        if (JournalEntryIds != null && JournalEntryIds.Any(id => id == Guid.Empty))
            return (false, "Please select valid journal entries.");

        return (true, null);
    }

    public PostingStatus ToCloseStatus()
        => (PostingStatus)PostingStatusId;
}
