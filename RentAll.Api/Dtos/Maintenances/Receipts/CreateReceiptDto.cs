using RentAll.Domain.Constants;
using RentAll.Domain.Models.Common;

namespace RentAll.Api.Dtos.Maintenances.Receipts;

public class CreateReceiptDto
{
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public List<Guid> PropertyIds { get; set; } = new List<Guid>();
    public DateOnly ReceiptDate { get; set; }
    public DateOnly DueDate { get; set; }
    public DateOnly AccountingPeriod { get; set; }
    public string BillNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int? CurrencyId { get; set; }
    public decimal? ExchangeRate { get; set; }
    public decimal? UsdAmount { get; set; }
    public string Description { get; set; } = string.Empty;
    public int? BankCardId { get; set; }
    public Guid? VendorId { get; set; }
    public string? VendorName { get; set; }
    public DateOnly? PaidDate { get; set; }
    public string? PaymentDescription { get; set; }
    public List<ReceiptSplitDto> Splits { get; set; } = new List<ReceiptSplitDto>();
    public int? AgreementLineId { get; set; }
    public string? ReceiptPath { get; set; }
    public bool NoReceiptAvailable { get; set; }
    public FileDetails? FileDetails { get; set; }
    public bool IsUtility { get; set; }
    public bool BusinessPrivate { get; set; }
    public bool IsActive { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OrganizationId == Guid.Empty)
            return (false, "OrganizationId is required");

        if (OfficeId <= 0)
            return (false, "OfficeId is required");

        var requiresPropertyIds = (Splits ?? new List<ReceiptSplitDto>())
            .Any(split => split.ReceiptTypeId != (int)ReceiptType.Company);

        var propertyIds = PropertyIds ?? new List<Guid>();
        var hasCompanyPropertyId = propertyIds.Any(ReceiptPropertyConstants.IsCompanyPropertyId);
        var hasRealPropertyIds = propertyIds.Any(id => !ReceiptPropertyConstants.IsCompanyPropertyId(id));

        if (requiresPropertyIds && !hasRealPropertyIds && !hasCompanyPropertyId)
            return (false, "At least one PropertyId is required");

        if (ReceiptDate == default)
            return (false, "ReceiptDate is required");

        if (string.IsNullOrWhiteSpace(Description))
            return (false, "Description is required");

        if (Splits == null || Splits.Count == 0)
            return (false, "At least one split is required");

        foreach (var split in Splits)
        {
            var (isValid, errorMessage) = split.IsValid();
            if (!isValid)
                return (false, $"Split validation failed: {errorMessage}");
        }

        if (!CurrencyId.HasValue)
            return (false, "CurrencyId is required");

        if (!Enum.IsDefined(typeof(Currency), CurrencyId.Value))
            return (false, $"Invalid Currency value: {CurrencyId}");

        if (ExchangeRate is <= 0)
            return (false, "ExchangeRate must be greater than zero");

        if (UsdAmount is <= 0)
            return (false, "UsdAmount must be greater than zero");

        return (true, null);
    }

    public Receipt ToModel(string receiptCode, Guid currentUser)
    {
        var normalizedBankCardId = BankCardId is > 0 ? BankCardId : null;
        var initialPaidAmount = normalizedBankCardId.HasValue ? Amount : 0;
        return new Receipt
        {
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            ReceiptCode = receiptCode.Trim(),
            PropertyIds = PropertyIds,
            ReceiptDate = ReceiptDate,
            DueDate = DueDate,
            AccountingPeriod = AccountingPeriod,
            BillNumber = BillNumber,
            Amount = Amount,
            CurrencyId = CurrencyId!.Value,
            Description = Description,
            BankCardId = normalizedBankCardId,
            VendorId = VendorId,
            VendorName = VendorName,
            PaidAmount = initialPaidAmount,
            PaidDate = PaidDate,
            PaymentDescription = PaymentDescription,
            Splits = Splits.Select(split => split.ToModel()).ToList(),
            AgreementLineId = AgreementLineId,
            ReceiptPath = null,
            NoReceiptAvailable = NoReceiptAvailable,
            PaymentTypeId = 0,
            CheckPrinted = false,
            IsUtility = IsUtility,
            BusinessPrivate = BusinessPrivate,
            IsActive = true,
            CreatedBy = currentUser
        };
    }
}
