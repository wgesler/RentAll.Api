namespace RentAll.Api.Dtos.Accounting.Invoices;

public class GetMissingInvoicesDto
{
    public int[] OfficeIds { get; set; } = [];

    public string ResolvedOfficeIds => string.Join(",", OfficeIds);

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OfficeIds == null || OfficeIds.Length == 0)
            return (false, "Please select at least one office.");

        if (OfficeIds.Any(id => id <= 0))
            return (false, "Please select valid offices.");

        return (true, null);
    }
}
