namespace RentAll.Api.Dtos.Accounting.CostCodes;

public class UpdateCostCodeDto
{
    public int CostCodeId { get; set; }
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public string CostCode { get; set; } = string.Empty;
    public int TransactionTypeId { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid(string currentOffices)
    {
        if (CostCodeId <= 0)
            return (false, "Cost code is required.");

        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (OfficeId <= 0)
            return (false, "Office is required.");

        if (!currentOffices.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(id => int.Parse(id) == OfficeId))
            return (false, "You do not have access to this office. Please contact your administrator.");

        if (string.IsNullOrWhiteSpace(CostCode))
            return (false, "Cost code is required.");

        if (!Enum.IsDefined(typeof(TransactionType), TransactionTypeId))
            return (false, "Please select a valid transaction type.");

        if (string.IsNullOrWhiteSpace(Description))
            return (false, "Description is required.");

        return (true, null);
    }

    public CostCode ToModel()
    {
        return new CostCode
        {
            CostCodeId = CostCodeId,
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            Code = CostCode,
            TransactionType = (TransactionType)TransactionTypeId,
            Description = Description,
            IsActive = IsActive
        };
    }
}
