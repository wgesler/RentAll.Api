namespace RentAll.Api.Dtos.Reports;

public class GetEscrowReportJournalEntryLineDto
{
    public int[] OfficeIds { get; set; } = [];
    public Guid? PropertyId { get; set; }
    public string Metric { get; set; } = string.Empty;
    public DateOnly? EndDate { get; set; }
    public bool IncludeUnposted { get; set; }

    public string ResolvedOfficeIds => string.Join(",", OfficeIds);

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OfficeIds == null || OfficeIds.Length == 0)
            return (false, "Please select at least one office.");

        if (OfficeIds.Any(id => id <= 0))
            return (false, "Please select valid offices.");

        if (!EndDate.HasValue)
            return (false, "End date is required.");

        if (!string.IsNullOrWhiteSpace(Metric))
        {
            var metric = Metric.Trim().ToLowerInvariant();
            if (metric != "arbalance"
                && metric != "prepaids"
                && metric != "notcollected"
                && metric != "total"
                && metric != "e2"
                && metric != "escrowbankbalance"
                && metric != "transfer")
            {
                return (false, "Please select a valid report amount.");
            }
        }

        return (true, null);
    }

    public EscrowReportJournalEntryDrillDownCriteria ToCriteria(Guid organizationId)
    {
        return new EscrowReportJournalEntryDrillDownCriteria
        {
            OrganizationId = organizationId,
            OfficeIds = ResolvedOfficeIds,
            PropertyId = PropertyId,
            Metric = (Metric ?? string.Empty).Trim(),
            EndDate = EndDate,
            IncludeUnposted = IncludeUnposted
        };
    }
}
