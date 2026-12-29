namespace RentAll.Api.Dtos.Maintenances.ReceiptDrafts;

public class GetReceiptDraftsDto
{
    public int[] OfficeIds { get; set; } = [];
    public Guid? PropertyId { get; set; }
    public bool? IsActive { get; set; }
    public bool IncludeInactive { get; set; }
    public bool IncludePromoted { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public ReceiptKind? ReceiptKind { get; set; }
    public Guid? VendorId { get; set; }
    public ReceiptDraftSourceFlags? DraftSourceFlags { get; set; }

    public string ResolvedOfficeIds => string.Join(",", OfficeIds);

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OfficeIds == null || OfficeIds.Length == 0)
            return (false, "Please select at least one office.");

        if (OfficeIds.Any(id => id <= 0))
            return (false, "Please select valid offices.");

        if (StartDate.HasValue && EndDate.HasValue && EndDate.Value < StartDate.Value)
            return (false, "End date must be on or after start date.");

        if (ReceiptKind.HasValue && !Enum.IsDefined(typeof(ReceiptKind), ReceiptKind.Value))
            return (false, "Please select a valid receipt kind.");

        if (DraftSourceFlags.HasValue && !Enum.IsDefined(typeof(ReceiptDraftSourceFlags), DraftSourceFlags.Value))
            return (false, "Please select a valid draft source.");

        return (true, null);
    }
}
