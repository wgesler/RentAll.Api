namespace RentAll.Api.Dtos.Accounting.Invoices;

public class CreateBillingMonthlyDataDto
{
    public string InvoiceCode { get; set; } = string.Empty;
    public Guid OrganizationId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (EndDate < StartDate)
            return (false, "End date must be on or after start date.");

        return (true, null);
    }
}
