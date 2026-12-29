namespace RentAll.Api.Dtos.Health;

public class HealthCheckRequestDto
{
    public int[] OfficeIds { get; set; } = [];

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OfficeIds != null && OfficeIds.Any(id => id <= 0))
            return (false, "Please select valid offices.");

        return (true, null);
    }
}

public class PaymentHealthCheckRequestDto : HealthCheckRequestDto
{
    public int? PaymentKindId { get; set; }

    public new (bool IsValid, string? ErrorMessage) IsValid()
    {
        var (baseValid, baseError) = base.IsValid();
        if (!baseValid)
            return (baseValid, baseError);

        if (PaymentKindId.HasValue && PaymentKindId.Value is not (0 or 1 or 2))
            return (false, "Please select a valid payment type.");

        return (true, null);
    }
}

public class HealthRebuildRequestDto
{
    public int OfficeId { get; set; }
    public string DocumentType { get; set; } = string.Empty;
    public Guid DocumentId { get; set; }
    public Guid? RelatedId { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OfficeId <= 0)
            return (false, "Office is required.");
        if (DocumentId == Guid.Empty)
            return (false, "Document is required.");
        if (string.IsNullOrWhiteSpace(DocumentType))
            return (false, "Document type is required.");

        return (true, null);
    }
}
