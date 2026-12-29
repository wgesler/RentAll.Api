namespace RentAll.Api.Dtos.Accounting.JournalEntries;

public class SyncJournalEntriesRequestDto
{
    public int[] OfficeIds { get; set; } = [];
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OfficeIds != null && OfficeIds.Any(id => id <= 0))
            return (false, "Please select valid offices.");

        return (true, null);
    }
}
