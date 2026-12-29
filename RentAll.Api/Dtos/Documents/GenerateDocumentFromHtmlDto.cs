namespace RentAll.Api.Dtos.Documents;

public class GenerateDocumentFromHtmlDto
{
    public Guid OrganizationId { get; set; }
    public int? OfficeId { get; set; }
    public Guid? PropertyId { get; set; }
    public Guid? ReservationId { get; set; }
    public int DocumentTypeId { get; set; }
    public string HtmlContent { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public bool Landscape { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (string.IsNullOrWhiteSpace(HtmlContent))
            return (false, "Document content is required.");

        if (!Enum.IsDefined(typeof(DocumentType), DocumentTypeId))
            return (false, "Please select a valid document type.");

        return (true, null);
    }
}
