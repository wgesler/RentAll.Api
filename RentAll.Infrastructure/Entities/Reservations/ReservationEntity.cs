namespace RentAll.Infrastructure.Entities.Reservations;

public class ReservationEntity
{
    public Guid ReservationId { get; set; }
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public string OfficeName { get; set; } = string.Empty;
    public Guid PropertyId { get; set; }
    public string PropertyCode { get; set; } = string.Empty;
    public int NoticeStatusId { get; set; }
    public Guid? AgentId { get; set; }
    public string ReservationCode { get; set; } = string.Empty;
    public int ReservationTypeId { get; set; }
    public int ReservationStatusId { get; set; }
    public int ReservationNoticeId { get; set; }
    public string ContactIds { get; set; } = "[]";
    public string ContactName { get; set; } = string.Empty;
    public Guid? CompanyId { get; set; }
    public string? CompanyName { get; set; } = string.Empty;
    public int NumberOfPeople { get; set; }
    public string? TenantName { get; set; }
    public string? ReferenceNo { get; set; }
    public string? ExternalRefNo { get; set; }
    public DateOnly ArrivalDate { get; set; }
    public DateOnly DepartureDate { get; set; }
    public DateOnly? BillingStartDate { get; set; }
    public DateOnly? BillingEndDate { get; set; }
    public int CheckInTimeId { get; set; }
    public int CheckOutTimeId { get; set; }
    public string? LockBoxCode { get; set; }
    public string? UnitTenantCode { get; set; }
    public string? GarageCode { get; set; }

    // Billing Fields
    public int BillingMethodId { get; set; }
    public int? NumberConsentId { get; set; }
    public int ProrateTypeId { get; set; }
    public int BillingTypeId { get; set; }
    public decimal BillingRate { get; set; }
    public decimal Deposit { get; set; }
    public int DepositTypeId { get; set; }
    public bool DepositReturned { get; set; }
    public bool PaymentProcessed { get; set; }
    public decimal DepartureFee { get; set; }
    public decimal PropertyProtectionFee { get; set; }
    public decimal AdministrativeFee { get; set; }
    public decimal ApplicationFee { get; set; }
    public decimal MonthlyUtilityAllowance { get; set; }

    // Pets and Maids
    public bool HasPets { get; set; }
    public decimal PetFee { get; set; }
    public decimal PetSecurityDeposit { get; set; }
    public int NumberOfPets { get; set; }
    public string? PetDescription { get; set; }
    public bool TenantPaysPets { get; set; }
    public bool MaidService { get; set; }
    public decimal MaidServiceFee { get; set; }
    public int FrequencyId { get; set; }
    public DateOnly MaidStartDate { get; set; }
    public Guid? MaidUserId { get; set; }
    public bool TenantPaysMaid { get; set; }
    public bool ReferralFee { get; set; }
    public int ReferralMethodId { get; set; }
    public decimal ReferralPercentage { get; set; }
    public decimal ReferralFlatRate { get; set; }
    public decimal Taxes { get; set; }
    public string? Notes { get; set; }

    // Payment Fields
    public string? ExtraFeeLines { get; set; }
    public bool AllowExtensions { get; set; }
    public bool BilledToEmployer { get; set; }
    public bool CollapseCharges { get; set; }
    public int InvoiceMethodId { get; set; }
    public int CurrencyId { get; set; }
    public int CurrentInvoiceNo { get; set; }
    public bool OverrideOwnerPayout { get; set; }
    public int? ManagementFeeTypeId { get; set; }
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

    public bool IsActive { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset ModifiedOn { get; set; }
    public Guid ModifiedBy { get; set; }

}
