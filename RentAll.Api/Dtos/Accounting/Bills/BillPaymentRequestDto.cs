namespace RentAll.Api.Dtos.Accounting.Bills;

public class BillPaymentRequestDto
{
    public DateOnly PaymentDate { get; set; }
    public int ChartOfAccountId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int PaymentTypeId { get; set; }
    public int? CostCodeId { get; set; }
    public List<Guid> Bills { get; set; } = new List<Guid>();

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (PaymentDate == default)
            return (false, "Payment date is required.");

        if (ChartOfAccountId <= 0)
            return (false, "Account is required.");

        if (!Enum.IsDefined(typeof(PaymentType), PaymentTypeId))
            return (false, "Please select a valid payment type.");

        if (Amount == 0)
            return (false, "Please enter a payment amount.");

        if (Bills.Count <= 0)
            return (false, "Please select at least one bill.");

        if (Bills.Any(billId => billId == Guid.Empty))
            return (false, "Please select valid bills.");

        return (true, null);
    }
}
