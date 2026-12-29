namespace RentAll.Api.Dtos.Reports;

public class GetOwnerReportJournalEntryLineDto
{
    public int[] OfficeIds { get; set; } = [];
    public Guid OwnerId { get; set; }
    public Guid? PropertyId { get; set; }
    public string Metric { get; set; } = string.Empty;
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    public string ResolvedOfficeIds => string.Join(",", OfficeIds);

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OfficeIds == null || OfficeIds.Length == 0)
            return (false, "Please select at least one office.");

        if (OfficeIds.Any(id => id <= 0))
            return (false, "Please select valid offices.");

        if (OwnerId == Guid.Empty)
            return (false, "Owner is required.");

        if (!string.IsNullOrWhiteSpace(Metric))
        {
            var metric = Metric.Trim().ToLowerInvariant();
            if (metric != "expected"
                && metric != "prepaid"
                && metric != "paidincome"
                && metric != "outstanding"
                && metric != "income"
                && metric != "expenses"
                && metric != "balance")
            {
                return (false, "Please select a valid report amount.");
            }
        }

        if (StartDate.HasValue && EndDate.HasValue && EndDate.Value < StartDate.Value)
            return (false, "End date must be on or after start date.");

        return (true, null);
    }

    public OwnerReportJournalEntryDrillDownCriteria ToCriteria(Guid organizationId)
    {
        return new OwnerReportJournalEntryDrillDownCriteria
        {
            OrganizationId = organizationId,
            OfficeIds = ResolvedOfficeIds,
            OwnerId = OwnerId,
            PropertyId = PropertyId,
            Metric = (Metric ?? string.Empty).Trim(),
            StartDate = StartDate,
            EndDate = EndDate
        };
    }
}
