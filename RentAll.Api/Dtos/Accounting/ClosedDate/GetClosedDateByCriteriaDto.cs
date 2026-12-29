namespace RentAll.Api.Dtos.Accounting.ClosedDate;

public class GetClosedDateByCriteriaDto
{
    public List<int> OfficeIds { get; set; } = new();
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public int? PostingStatusId { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid(string currentOffices)
    {
        var allowedOfficeIds = currentOffices
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(id => int.Parse(id))
            .ToHashSet();

        var officeIds = (OfficeIds ?? new List<int>()).Where(id => id > 0).Distinct().ToList();
        if (officeIds.Count == 0)
            return (false, "Please select at least one office.");

        if (officeIds.Any(id => !allowedOfficeIds.Contains(id)))
            return (false, "You do not have access to this office. Please contact your administrator.");

        if (StartDate != null && EndDate != null && StartDate > EndDate)
            return (false, "Start date must be on or before end date.");

        if (PostingStatusId != null && !Enum.IsDefined(typeof(Domain.Enums.PostingStatus), PostingStatusId.Value))
            return (false, "Please select soft close or hard close.");

        return (true, null);
    }

    public string ToOfficeIdsCsv()
        => string.Join(',', (OfficeIds ?? new List<int>()).Where(id => id > 0).Distinct());
}
