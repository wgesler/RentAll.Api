using RentAll.Domain.Enums;

namespace RentAll.Domain.Models;

public class Reservation
{
    public Guid ReservationId { get; set; }
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public string OfficeName { get; set; } = string.Empty;
    public string ReservationCode { get; set; } = string.Empty;
    public Guid? AgentId { get; set; }
    public Guid PropertyId { get; set; }
    public string PropertyCode { get; set; } = string.Empty;
    public int NoticeStatusId { get; set; }
    public List<Guid> ContactIds { get; set; } = new List<Guid>();
    public string ContactName { get; set; } = string.Empty;
    public Guid? CompanyId { get; set; }
    public string? CompanyName { get; set; } = string.Empty;
    public ReservationType ReservationType { get; set; }
    public ReservationStatus ReservationStatus { get; set; }
    public ReservationNotice ReservationNotice { get; set; }
    public int NumberOfPeople { get; set; }
    public string? TenantName { get; set; }
    public string? ReferenceNo { get; set; }
    public string? ExternalRefNo { get; set; }
    public DateOnly ArrivalDate { get; set; }
    public DateOnly DepartureDate { get; set; }
    public DateOnly? BillingStartDate { get; set; }
    public DateOnly? BillingEndDate { get; set; }
    public CheckInTime CheckInTime { get; set; }
    public CheckOutTime CheckOutTime { get; set; }
    public string? LockBoxCode { get; set; }
    public string? UnitTenantCode { get; set; }
    public string? GarageCode { get; set; }
    public BillingMethod BillingMethod { get; set; }
    public int? NumberConsentId { get; set; }
    public ProrateType ProrateType { get; set; }
    public BillingType BillingType { get; set; }
    public decimal BillingRate { get; set; }
    public decimal Deposit { get; set; }
    public DepositType DepositType { get; set; }
    public bool DepositReturned { get; set; }
    public bool PaymentProcessed { get; set; }
    public decimal DepartureFee { get; set; }
    public decimal PropertyProtectionFee { get; set; }
    public decimal AdministrativeFee { get; set; }
    public decimal ApplicationFee { get; set; }
    public decimal MonthlyUtilityAllowance { get; set; }
    public bool HasPets { get; set; }
    public decimal PetFee { get; set; }
    public decimal PetSecurityDeposit { get; set; }
    public int NumberOfPets { get; set; }
    public string? PetDescription { get; set; }
    /// <summary>Corporate reservation with Tenant Incidentals: the pet charges go on the tenant's invoice.</summary>
    public bool TenantPaysPets { get; set; }
    public bool MaidService { get; set; }
    public decimal MaidServiceFee { get; set; }
    /// <summary>Not stored: set on the copy of the reservation that builds the tenant's invoice.</summary>
    public bool IsTenantBillingCopy { get; set; }
    public FrequencyType Frequency { get; set; }
    public DateOnly MaidStartDate { get; set; }
    public Guid? MaidUserId { get; set; }
    /// <summary>Corporate reservation with Tenant Incidentals: the maid service goes on the tenant's invoice.</summary>
    public bool TenantPaysMaid { get; set; }
    public bool ReferralFee { get; set; }
    public ReferralMethodType ReferralMethod { get; set; }
    public decimal ReferralPercentage { get; set; }
    public decimal ReferralFlatRate { get; set; }
    public decimal Taxes { get; set; }
    public string? Notes { get; set; }
    public List<ExtraFeeLine> ExtraFeeLines { get; set; } = new List<ExtraFeeLine>();

    /// <summary>A member-by-member copy (lists are shared; replace them on the copy rather than editing them).</summary>
    public Reservation ShallowCopy() => (Reservation)MemberwiseClone();
    public bool AllowExtensions { get; set; }
    public bool BilledToEmployer { get; set; }
    public bool CollapseCharges { get; set; }
    public InvoiceMethod InvoiceMethod { get; set; } = InvoiceMethod.Create;
    public Currency Currency { get; set; } = Currency.Usd;
    public bool OverrideOwnerPayout { get; set; }
    public ManagementFeeType? ManagementFeeType { get; set; }
    public decimal? FlatRateAmount { get; set; }
    public decimal? RevenueSplitOwner { get; set; }
    public decimal? RevenueSplitOffice { get; set; }

    public Guid? aCleanerUserId { get; set; }
    public DateOnly? aCleaningDate { get; set; }
    public Guid? aCarpetUserId { get; set; }
    public DateOnly? aCarpetDate { get; set; }
    public Guid? aInspectorUserId { get; set; }
    public DateOnly? aInspectingDate { get; set; }

    public Guid? dCleanerUserId { get; set; }
    public DateOnly? dCleaningDate { get; set; }
    public Guid? dCarpetUserId { get; set; }
    public DateOnly? dCarpetDate { get; set; }
    public Guid? dInspectorUserId { get; set; }
    public DateOnly? dInspectingDate { get; set; }

    public int CurrentInvoiceNo { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset ModifiedOn { get; set; }
    public Guid ModifiedBy { get; set; }

}
