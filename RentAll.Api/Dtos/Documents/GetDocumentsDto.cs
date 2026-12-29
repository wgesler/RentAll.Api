namespace RentAll.Api.Dtos.Documents;

public class GetDocumentsDto
{
    public int[] OfficeIds { get; set; } = [];
    public Guid? PropertyId { get; set; }
    public string? DocumentTypeIds { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    public string ResolvedOfficeIds => string.Join(",", OfficeIds);

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OfficeIds == null || OfficeIds.Length == 0)
            return (false, "Please select at least one office.");

        if (OfficeIds.Any(id => id <= 0))
            return (false, "Please select valid offices.");

        if (!string.IsNullOrWhiteSpace(DocumentTypeIds))
        {
            var typeIds = DocumentTypeIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (typeIds.Length == 0)
                return (false, "Please select at least one document type.");

            foreach (var typeId in typeIds)
            {
                if (!int.TryParse(typeId, out var parsed) || parsed < 0)
                    return (false, "Please select valid document types.");
            }
        }

        if (StartDate.HasValue && EndDate.HasValue && EndDate.Value < StartDate.Value)
            return (false, "End date must be on or after start date.");

        return (true, null);
    }
}
