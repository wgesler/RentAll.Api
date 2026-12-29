namespace RentAll.Api.Dtos.Accounting.JournalEntryLines;

public class GetOwnerApAgingJournalEntryLinesDto
{
    public int[] OfficeIds { get; set; } = [];
    public bool IncludeUnposted { get; set; } = true;
    public DateOnly? EndDate { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OfficeIds == null || OfficeIds.Length == 0)
            return (false, "Please select at least one office.");

        if (OfficeIds.Any(id => id <= 0))
            return (false, "Please select valid offices.");

        return (true, null);
    }
}
