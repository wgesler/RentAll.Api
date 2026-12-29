namespace RentAll.Api.Dtos.Accounting.ExtraFeeLines;

public class UpdateExtraFeeLineDto
{
    public int ExtraFeeLineId { get; set; }
    public Guid ReservationId { get; set; }
    public string FeeDescription { get; set; } = string.Empty;
    public decimal FeeAmount { get; set; }
    public int FeeFrequencyId { get; set; }
    public int CostCodeId { get; set; }
    public bool TenantPays { get; set; }
    public DateOnly? StartDate { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {

        if (ReservationId == Guid.Empty)
            return (false, "Reservation is required.");

        if (string.IsNullOrWhiteSpace(FeeDescription))
            return (false, "Fee description is required.");

        if (!Enum.IsDefined(typeof(FrequencyType), FeeFrequencyId))
            return (false, "Please select a valid fee frequency.");

        if (CostCodeId <= 0)
            return (false, "Cost code is required.");

        return (true, null);
    }

    public ExtraFeeLine ToModel()
    {
        return new ExtraFeeLine
        {
            ExtraFeeLineId = ExtraFeeLineId,
            ReservationId = ReservationId,
            FeeDescription = FeeDescription,
            FeeAmount = FeeAmount,
            FeeFrequency = (FrequencyType)FeeFrequencyId,
            CostCodeId = CostCodeId,
            TenantPays = TenantPays,
            StartDate = StartDate
        };
    }
}
