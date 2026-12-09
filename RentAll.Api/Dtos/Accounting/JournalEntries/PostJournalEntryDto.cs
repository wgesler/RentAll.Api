namespace RentAll.Api.Dtos.Accounting.JournalEntries;

public class PostJournalEntryDto
{
    public DateOnly? AccountingPeriod { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        return (true, null);
    }
}
