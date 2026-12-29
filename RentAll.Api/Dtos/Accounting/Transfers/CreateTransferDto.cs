namespace RentAll.Api.Dtos.Accounting.Transfers;

public class CreateTransferDto
{
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public DateOnly TransferDate { get; set; }
    public DateOnly AccountingPeriod { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public Guid? PropertyId { get; set; }
    public int? BankAccountId { get; set; }
    public List<TransferSplitDto> Splits { get; set; } = new List<TransferSplitDto>();
    public bool IsActive { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (OfficeId <= 0)
            return (false, "Office is required.");

        if (TransferDate == default)
            return (false, "Transfer date is required.");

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

    public Transfer ToModel(string transferCode, Guid currentUser)
    {
        return new Transfer
        {
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            TransferCode = transferCode.Trim(),
            TransferDate = TransferDate,
            AccountingPeriod = AccountingPeriod,
            Amount = Amount,
            Description = Description,
            PropertyId = PropertyId == Guid.Empty ? null : PropertyId,
            BankAccountId = BankAccountId is > 0 ? BankAccountId : null,
            Splits = Splits.Select(split => split.ToModel()).ToList(),
            IsActive = IsActive,
            CreatedBy = currentUser
        };
    }
}
