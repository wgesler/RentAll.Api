using RentAll.Domain.Models.Common;

namespace RentAll.Api.Dtos.Properties.PropertyAgreements;

public class UpdatePropertyAgreementDto
{
    public Guid PropertyId { get; set; }
    public int? ManagementFeeTypeId { get; set; }
    public decimal? FlatRateAmount { get; set; }
    public FileDetails? W9FileDetails { get; set; }
    public FileDetails? InsuranceFileDetails { get; set; }
    public DateOnly? InsuranceExpiration { get; set; }
    public string? W9Path { get; set; }
    public string? InsurancePath { get; set; }
    public string? AgreementPath { get; set; }
    public FileDetails? AgreementFileDetails { get; set; }
    public int? Markup { get; set; }
    public decimal? RevenueSplitOwner { get; set; }
    public decimal? RevenueSplitOffice { get; set; }
    public decimal? WorkingCapitalBalance { get; set; }
    public decimal? LinenAndTowelFee { get; set; }
    public bool? IsMonthly { get; set; }
    public decimal? HourlyLaborCost { get; set; }
    public string? BankName { get; set; }
    public string? RoutingNumber { get; set; }
    public string? AccountNumber { get; set; }
    public int OwnerPaymentTypeId { get; set; }
    public string? Notes { get; set; }
    public List<UpdatePropertyAgreementLineDto> AgreementLines { get; set; } = new();

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (PropertyId == Guid.Empty)
            return (false, "Property is required.");

        if (ManagementFeeTypeId.HasValue && !Enum.IsDefined(typeof(ManagementFeeType), ManagementFeeTypeId.Value))
            return (false, "Please select a valid management fee type.");

        if (!Enum.IsDefined(typeof(OwnerPaymentType), OwnerPaymentTypeId))
            return (false, "Please select a valid owner payment type.");

        if (FlatRateAmount.HasValue && FlatRateAmount.Value < 0)
            return (false, "Flat rate amount cannot be negative.");

        if (HourlyLaborCost.HasValue && HourlyLaborCost.Value < 0)
            return (false, "Hourly labor cost cannot be negative.");

        if (Markup.HasValue && Markup.Value < 0)
            return (false, "Markup cannot be negative.");

        if (RevenueSplitOwner.HasValue && (RevenueSplitOwner.Value < 0 || RevenueSplitOwner.Value > 100))
            return (false, "Owner revenue split must be between 0 and 100.");

        if (RevenueSplitOffice.HasValue && (RevenueSplitOffice.Value < 0 || RevenueSplitOffice.Value > 100))
            return (false, "Office revenue split must be between 0 and 100.");

        if (RevenueSplitOwner.HasValue && RevenueSplitOffice.HasValue
            && Math.Abs(RevenueSplitOwner.Value + RevenueSplitOffice.Value - 100m) > 0.01m)
            return (false, "The owner and office revenue splits must add up to 100.");

        foreach (var line in AgreementLines ?? new List<UpdatePropertyAgreementLineDto>())
        {
            var (isLineValid, lineError) = line.IsValid();
            if (!isLineValid)
                return (false, $"Agreement line: {lineError}");
        }

        return (true, null);
    }

    public PropertyAgreement ToModel(PropertyAgreement existing, Guid organizationId)
    {
        return new PropertyAgreement
        {
            PropertyId = PropertyId,
            OrganizationId = existing.OrganizationId != Guid.Empty ? existing.OrganizationId : organizationId,
            OfficeId = existing.OfficeId,
            ManagementFeeType = ManagementFeeTypeId.HasValue
                ? (ManagementFeeType)ManagementFeeTypeId.Value
                : existing.ManagementFeeType,
            FlatRateAmount = FlatRateAmount ?? existing.FlatRateAmount,
            W9Path = W9Path,
            InsurancePath = InsurancePath,
            InsuranceExpiration = InsuranceExpiration,
            AgreementPath = AgreementPath,
            Markup = Markup ?? existing.Markup,
            RevenueSplitOwner = RevenueSplitOwner ?? existing.RevenueSplitOwner,
            RevenueSplitOffice = RevenueSplitOffice ?? existing.RevenueSplitOffice,
            WorkingCapitalBalance = WorkingCapitalBalance ?? existing.WorkingCapitalBalance,
            LinenAndTowelFee = LinenAndTowelFee ?? existing.LinenAndTowelFee,
            IsMonthly = IsMonthly ?? existing.IsMonthly,
            HourlyLaborCost = HourlyLaborCost ?? existing.HourlyLaborCost,
            BankName = BankName,
            RoutingNumber = RoutingNumber,
            AccountNumber = AccountNumber,
            OwnerPaymentType = (OwnerPaymentType)OwnerPaymentTypeId,
            Notes = Notes,
            AgreementLines = AgreementLines?.Select(line =>
            {
                var existingLine = existing.AgreementLines?.FirstOrDefault(item => item.AgreementLineId == line.AgreementLineId);
                return line.ToModel(PropertyId, organizationId, existingLine);
            }).ToList() ?? new List<AgreementLine>()
        };
    }
}
