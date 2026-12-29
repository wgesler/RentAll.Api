namespace RentAll.Api.Dtos.Emails.Emails;

public class GetEmailsDto
{
    public int[] OfficeIds { get; set; } = [];
    public Guid? PropertyId { get; set; }
    public Guid? ReservationId { get; set; }
    public string? EmailTypeIds { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    public string ResolvedOfficeIds => string.Join(",", OfficeIds);

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OfficeIds == null || OfficeIds.Length == 0)
            return (false, "Please select at least one office.");

        if (OfficeIds.Any(id => id <= 0))
            return (false, "Please select valid offices.");

        if (ReservationId.HasValue && ReservationId.Value == Guid.Empty)
            return (false, "Please select a valid reservation.");

        if (!string.IsNullOrWhiteSpace(EmailTypeIds))
        {
            var typeIds = EmailTypeIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (typeIds.Length == 0)
                return (false, "Please select at least one email type.");

            foreach (var typeId in typeIds)
            {
                if (!int.TryParse(typeId, out var parsed) || parsed < 0)
                    return (false, "Please select valid email types.");
            }
        }

        if (StartDate.HasValue && EndDate.HasValue && EndDate.Value < StartDate.Value)
            return (false, "End date must be on or after start date.");

        return (true, null);
    }
}
