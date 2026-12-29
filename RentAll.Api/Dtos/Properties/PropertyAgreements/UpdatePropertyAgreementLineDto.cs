namespace RentAll.Api.Dtos.Properties.PropertyAgreements;

public class UpdatePropertyAgreementLineDto
{
    public int? AgreementLineId { get; set; }
    public Guid? PropertyId { get; set; }
    public int? OfficeId { get; set; }
    public string? Title { get; set; }
    public Guid? VendorId { get; set; }
    public string? VendorName { get; set; }
    public int? BankCardId { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public decimal? Deposit { get; set; }
    public decimal? OneTime { get; set; }
    public decimal? Monthly { get; set; }
    public decimal? Daily { get; set; }
    public int CurrencyId { get; set; }
    public int? ChartOfAccountId { get; set; }
    public bool? IsRent { get; set; }
    public int ReceiptTypeId { get; set; } = (int)ReceiptType.Company;
    public string? Notes { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid(bool agreementLineIdRequired = false)
    {
        if (agreementLineIdRequired && (!AgreementLineId.HasValue || AgreementLineId.Value <= 0))
            return (false, "Agreement line is required.");

        if (!StartDate.HasValue)
            return (false, "Start date is required.");

        if (EndDate.HasValue && EndDate.Value < StartDate.Value)
            return (false, "End date must be on or after the start date.");

        if (!Deposit.HasValue)
            return (false, "Deposit is required.");

        if (!OneTime.HasValue)
            return (false, "One-time amount is required.");

        if (!Monthly.HasValue)
            return (false, "Monthly amount is required.");

        if (!Daily.HasValue)
            return (false, "Daily amount is required.");

        if (Deposit.Value < 0 || OneTime.Value < 0 || Monthly.Value < 0 || Daily.Value < 0)
            return (false, "Deposit, one-time, monthly and daily amounts must be zero or greater.");

        if (!Enum.IsDefined(typeof(Currency), CurrencyId))
            return (false, "Please select a valid currency.");

        if (ReceiptTypeId != (int)ReceiptType.Tenant && ReceiptTypeId != (int)ReceiptType.Owner && ReceiptTypeId != (int)ReceiptType.Company)
            return (false, "Receipt type must be Tenant, Owner, or Company.");

        return (true, null);
    }

    public AgreementLine ToModel(Guid? defaultPropertyId, Guid organizationId, AgreementLine? existingLine = null)
    {
        var resolvedPropertyId = PropertyId.HasValue
            ? NormalizePropertyId(PropertyId)
            : existingLine?.AgreementId ?? NormalizePropertyId(defaultPropertyId);

        return new AgreementLine
        {
            AgreementLineId = AgreementLineId ?? 0,
            AgreementId = resolvedPropertyId,
            OrganizationId = existingLine is { OrganizationId: var existingOrgId } && existingOrgId != Guid.Empty
                ? existingOrgId
                : organizationId,
            OfficeId = OfficeId is > 0 ? OfficeId : null,
            Title = string.IsNullOrWhiteSpace(Title) ? null : Title.Trim(),
            VendorId = NormalizeBankCardId(BankCardId).HasValue ? null : VendorId,
            VendorName = NormalizeBankCardId(BankCardId).HasValue ? NormalizeVendorName(VendorName) : null,
            BankCardId = NormalizeBankCardId(BankCardId),
            StartDate = StartDate!.Value,
            EndDate = EndDate,
            Deposit = Deposit!.Value,
            OneTime = OneTime!.Value,
            Monthly = Monthly!.Value,
            Daily = Daily!.Value,
            CurrencyId = CurrencyId,
            ChartOfAccountId = ChartOfAccountId,
            IsRent = IsRent ?? false,
            ReceiptTypeId = ReceiptTypeId,
            Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim()
        };
    }

    private static int? NormalizeBankCardId(int? bankCardId)
    {
        return bankCardId is > 0 ? bankCardId : null;
    }

    private static string? NormalizeVendorName(string? vendorName)
    {
        return string.IsNullOrWhiteSpace(vendorName) ? null : vendorName.Trim();
    }

    private static Guid? NormalizePropertyId(Guid? propertyId)
    {
        if (!propertyId.HasValue || propertyId.Value == Guid.Empty)
            return null;

        return propertyId.Value;
    }
}
