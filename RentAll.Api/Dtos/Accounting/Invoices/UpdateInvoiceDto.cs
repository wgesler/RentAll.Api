using RentAll.Api.Dtos.Accounting.LedgerLines;

namespace RentAll.Api.Dtos.Accounting.Invoices;

public class UpdateInvoiceDto
{
    public Guid InvoiceId { get; set; }
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public string OfficeName { get; set; } = string.Empty;
    public string InvoiceCode { get; set; } = string.Empty;
    public Guid? ReservationId { get; set; }
    public string? ReservationCode { get; set; }
    public Guid? PropertyId { get; set; }
    public string? PropertyCode { get; set; }
    public Guid? ContactId { get; set; }
    public string? ContactName { get; set; }
    public string? ResponsibleParty { get; set; }
    public DateOnly InvoiceDate { get; set; }
    public DateOnly DueDate { get; set; }
    public DateOnly AccountingPeriod { get; set; }
    public string? InvoicePeriod { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public string? Notes { get; set; }
    public int InvoiceKindId { get; set; }
    public bool IsActive { get; set; }
    public List<UpdateLedgerLineDto> LedgerLines { get; set; } = new List<UpdateLedgerLineDto>();
    public bool RefreshExchangeRate { get; set; }
    /// <summary>The amounts are USD (e.g. work orders, from bills): kept as sent, with the reservation-currency amounts worked out at the invoice's rate.</summary>
    public bool AmountsInUsd { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (OfficeId <= 0)
            return (false, "Office is required.");

        if (string.IsNullOrWhiteSpace(OfficeName))
            return (false, "Office name is required.");

        if (string.IsNullOrWhiteSpace(InvoiceCode))
            return (false, "Invoice code is required.");

        if (InvoiceDate == default)
            return (false, "Invoice date is required.");

        if (DueDate == default)
            return (false, "Due date is required.");

        if (AccountingPeriod == default)
            return (false, "Accounting period is required.");

        if (!Enum.IsDefined(typeof(InvoiceKind), InvoiceKindId))
            return (false, "Please select a valid invoice kind.");

        if (LedgerLines != null)
        {
            foreach (var line in LedgerLines)
            {
                var (isValid, errorMessage) = line.IsValid();
                if (!isValid)
                    return (false, $"Please correct the ledger lines. {errorMessage}");
            }
        }

        return (true, null);
    }

    public Invoice ToModel(Guid currentUser)
    {
        return new Invoice
        {
            InvoiceId = InvoiceId,
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            OfficeName = OfficeName,
            InvoiceCode = InvoiceCode,
            ReservationId = ReservationId,
            ReservationCode = ReservationCode,
            PropertyId = PropertyId,
            PropertyCode = PropertyCode,
            ContactId = ContactId,
            ContactName = ContactName ?? ResponsibleParty,
            ResponsibleParty = ResponsibleParty ?? ContactName,
            InvoiceDate = InvoiceDate,
            DueDate = DueDate,
            AccountingPeriod = AccountingPeriod,
            InvoicePeriod = InvoicePeriod,
            TotalAmount = TotalAmount,
            PaidAmount = PaidAmount,
            Notes = Notes,
            InvoiceKindId = InvoiceKindId,
            IsActive = IsActive,
            LedgerLines = LedgerLines?.Select(l => l.ToModel(currentUser)).ToList() ?? new List<LedgerLine>(),
            ModifiedBy = currentUser
        };
    }
}
