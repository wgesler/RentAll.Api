namespace RentAll.Api.Dtos.Accounting.Payments;

using RentAll.Domain.Enums;
using RentAll.Domain.Models;

public class UpdatePaymentWithBillAllocationsDto
{
    public Guid PaymentId { get; set; }
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public DateOnly PaymentDate { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public int? PaymentTypeId { get; set; }
    public int ChartOfAccountId { get; set; }
    public bool IsActive { get; set; }
    public List<PaymentBillAllocationDto> Allocations { get; set; } = new();

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (PaymentId == Guid.Empty)
            return (false, "Payment is required.");

        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (OfficeId <= 0)
            return (false, "Office is required.");

        if (PaymentDate == default)
            return (false, "Payment date is required.");

        if (ChartOfAccountId <= 0)
            return (false, "Account is required.");

        if (string.IsNullOrWhiteSpace(Description))
            return (false, "Description is required.");

        if (Allocations == null || Allocations.Count == 0)
            return (false, "Please apply the payment to at least one bill.");

        foreach (var allocation in Allocations)
        {
            var (isValid, errorMessage) = allocation.IsValid();
            if (!isValid)
                return (false, errorMessage);
        }

        var allocationTotal = Allocations.Sum(allocation => allocation.Amount);
        if (allocationTotal != Amount)
            return (false, "The total applied must equal the payment amount.");

        return (true, null);
    }

    public Payment ToModel(Guid currentUser)
    {
        return new Payment
        {
            PaymentId = PaymentId,
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            PaymentDate = PaymentDate,
            Amount = Amount,
            Description = Description,
            PaymentKindId = (int)PaymentKind.Bill,
            PaymentTypeId = PaymentTypeId is >= 0 ? PaymentTypeId : null,
            ChartOfAccountId = ChartOfAccountId,
            IsActive = IsActive,
            ModifiedBy = currentUser
        };
    }
}
