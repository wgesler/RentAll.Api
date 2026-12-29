namespace RentAll.Api.Dtos.Accounting.Payments;

using RentAll.Domain.Enums;
using RentAll.Domain.Models;

public class ApplyInvoicePaymentDto
{
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public DateOnly PaymentDate { get; set; }
    public decimal Amount { get; set; }
    public int CostCodeId { get; set; }
    public string Description { get; set; } = string.Empty;
    public int? PaymentTypeId { get; set; }
    public bool IsActive { get; set; } = true;
    public List<Guid> Invoices { get; set; } = new();
    public List<PaymentInvoiceAllocationDto> Allocations { get; set; } = new();

    public bool UsesExplicitAllocations => Allocations.Count > 0;

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (OfficeId <= 0)
            return (false, "Office is required.");

        if (PaymentDate == default)
            return (false, "Payment date is required.");

        if (CostCodeId <= 0)
            return (false, "Cost code is required.");

        if (string.IsNullOrWhiteSpace(Description))
            return (false, "Description is required.");

        if (Amount == 0)
            return (false, "Please enter a payment amount.");

        if (UsesExplicitAllocations)
        {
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

        if (Invoices.Count <= 0)
            return (false, "Please select at least one invoice.");

        return (true, null);
    }

    public Payment ToModel(Guid currentUser)
    {
        return new Payment
        {
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            PaymentDate = PaymentDate,
            Amount = Amount,
            CostCodeId = CostCodeId,
            Description = Description,
            PaymentKindId = (int)PaymentKind.Invoice,
            PaymentTypeId = PaymentTypeId is >= 0 ? PaymentTypeId : null,
            IsActive = IsActive,
            CreatedBy = currentUser
        };
    }

    public IReadOnlyList<Guid> ResolveInvoiceIdsForPostingCheck()
    {
        if (UsesExplicitAllocations)
            return Allocations.Select(allocation => allocation.InvoiceId).Distinct().ToList();

        return Invoices;
    }
}
