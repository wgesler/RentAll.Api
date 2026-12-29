namespace RentAll.Api.Dtos.Accounting.Invoices;

public class GetPreBillingInvoicesDto
{
    public int[] OfficeIds { get; set; } = [];
    public DateOnly BillingMonth { get; set; }

    public string ResolvedOfficeIds => string.Join(",", OfficeIds);

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OfficeIds == null || OfficeIds.Length == 0)
            return (false, "Please select at least one office.");

        if (OfficeIds.Any(id => id <= 0))
            return (false, "Please select valid offices.");

        if (BillingMonth == default)
            return (false, "Billing month is required.");

        if (BillingMonth.Day != 1)
            return (false, "Billing month must be the first day of the month.");

        return (true, null);
    }
}
