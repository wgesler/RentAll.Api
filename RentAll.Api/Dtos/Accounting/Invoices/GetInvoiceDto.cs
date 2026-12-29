namespace RentAll.Api.Dtos.Accounting.Invoices;

public class GetInvoiceDto
{
    public int[] OfficeIds { get; set; } = [];
    public Guid? ReservationId { get; set; }
    public Guid? PropertyId { get; set; }
    public string? InvoiceCode { get; set; }
    public bool? IsActive { get; set; }
    public bool IncludeInactive { get; set; }
    public bool IncludePaid { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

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
}
