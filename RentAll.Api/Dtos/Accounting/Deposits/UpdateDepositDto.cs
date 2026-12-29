namespace RentAll.Api.Dtos.Accounting.Deposits;

public class UpdateDepositDto
{
    public Guid DepositId { get; set; }
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public DateOnly DepositDate { get; set; }
    public DateOnly AccountingPeriod { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public Guid? PropertyId { get; set; }
    public int? BankAccountId { get; set; }
    public List<DepositSplitDto> Splits { get; set; } = new List<DepositSplitDto>();
    public bool IsActive { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (DepositId == Guid.Empty)
            return (false, "Deposit is required.");

        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (OfficeId <= 0)
            return (false, "Office is required.");

        if (DepositDate == default)
            return (false, "Deposit date is required.");

        if (AccountingPeriod == default)
            return (false, "Accounting period is required.");

        if (string.IsNullOrWhiteSpace(Description))
            return (false, "Description is required.");

        if (BankAccountId is null or <= 0)
            return (false, "Bank account is required.");

        if (Splits == null || Splits.Count == 0)
            return (false, "Please add at least one split.");

        foreach (var split in Splits)
        {
            var (isValid, errorMessage) = split.IsValid();
            if (!isValid)
                return (false, $"Please correct the splits. {errorMessage}");
        }

        return (true, null);
    }

    public Deposit ToModel(Guid currentUser)
    {
        return new Deposit
        {
            DepositId = DepositId,
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            DepositDate = DepositDate,
            AccountingPeriod = AccountingPeriod,
            Description = Description,
            Amount = Amount,
            PropertyId = PropertyId == Guid.Empty ? null : PropertyId,
            BankAccountId = BankAccountId is > 0 ? BankAccountId : null,
            Splits = Splits.Select(split => split.ToModel()).ToList(),
            IsActive = IsActive,
            ModifiedBy = currentUser
        };
    }
}
