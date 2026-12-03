using RentAll.Domain.Enums;

namespace RentAll.Domain.Models;

public class ExtraFeeLine
{
    public int ExtraFeeLineId { get; set; }
    public Guid? ReservationId { get; set; }
    public string FeeDescription { get; set; } = string.Empty;
    public decimal FeeAmount { get; set; }
    public FrequencyType FeeFrequency { get; set; }
    public int CostCodeId { get; set; }
    /// <summary>Corporate reservation with Tenant Incidentals: billed on the tenant's invoice, not the company's.</summary>
    public bool TenantPays { get; set; }
    /// <summary>One Time: billed on the invoice whose period holds this date. Recurring: counted from this date. Null: arrival.</summary>
    public DateOnly? StartDate { get; set; }
}
