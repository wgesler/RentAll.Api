namespace RentAll.Api.Dtos.Accounting.JournalEntryRecap;

public class GetJournalEntryRecapDto
{
    public int[] OfficeIds { get; set; } = [];
    public Guid? PropertyId { get; set; }
    public Guid? ReservationId { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public bool IncludeUnposted { get; set; } = true;
    public string RecapCategory { get; set; } = string.Empty;

    public string ResolvedOfficeIds => string.Join(",", OfficeIds);

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OfficeIds == null || OfficeIds.Length == 0)
            return (false, "Please select at least one office.");

        if (OfficeIds.Any(id => id <= 0))
            return (false, "Please select valid offices.");

        if (StartDate.HasValue && EndDate.HasValue && EndDate.Value < StartDate.Value)
            return (false, "End date must be on or after start date.");

        return (true, null);
    }

    public JournalEntryRecapGetCriteria ToCriteria(Guid organizationId)
    {
        return new JournalEntryRecapGetCriteria
        {
            OrganizationId = organizationId,
            OfficeIds = ResolvedOfficeIds,
            PropertyId = PropertyId,
            ReservationId = ReservationId,
            StartDate = StartDate,
            EndDate = EndDate,
            IncludeUnposted = IncludeUnposted,
            RecapCategory = (RecapCategory ?? string.Empty).Trim()
        };
    }
}
