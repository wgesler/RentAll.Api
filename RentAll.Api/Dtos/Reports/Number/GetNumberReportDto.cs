using System.Globalization;

namespace RentAll.Api.Dtos.Reports.Number;

/// <summary>Search criteria for the Number reports (Transactions, ACH Returns, Settlements).</summary>
public class GetNumberReportDto
{
    /// <summary>Each report reads Number live, so keep a run to about a month (Number caps its Reconcile query at 31 days).</summary>
    public const int MaxDays = 31;

    public int OfficeId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    /// <summary>Transactions: -1 all, 1 open, 2 settled, 3 failed, 4 returned, 5 void. Settlements: -1 all, 1 failed, 2 approved (Number's codes).</summary>
    public int Status { get; set; } = -1;
    /// <summary>Transactions only: "All", "Card" or "ACH".</summary>
    public string Kind { get; set; } = "All";

    public bool IncludesCard => !string.Equals(Kind, "ACH", StringComparison.OrdinalIgnoreCase);
    public bool IncludesAch => !string.Equals(Kind, "Card", StringComparison.OrdinalIgnoreCase);

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OfficeId <= 0)
            return (false, "Office is required");
        if (EndDate < StartDate)
            return (false, "End date must be on or after start date");
        if (EndDate.DayNumber - StartDate.DayNumber + 1 > MaxDays)
            return (false, $"Choose a date range of {MaxDays} days or less");
        if (Status is < -1 or > 5)
            return (false, "Status is not valid");
        if (!new[] { "All", "Card", "ACH" }.Contains(Kind, StringComparer.OrdinalIgnoreCase))
            return (false, "Kind must be All, Card or ACH");
        return (true, null);
    }

    /// <summary>Number's query language: merchant, created on or after the start date and before the day after the end date.</summary>
    public string ToNumberQuery(int merchId, int? status)
    {
        var query = string.Create(CultureInfo.InvariantCulture, $"(A={merchId})&&(C>='{StartDate:M/d/yyyy}')&&(C<'{EndDate.AddDays(1):M/d/yyyy}')");
        return status is { } code ? $"(B={code})&&{query}" : query;
    }
}
