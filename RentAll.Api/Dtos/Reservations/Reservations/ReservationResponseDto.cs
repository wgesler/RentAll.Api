using RentAll.Api.Dtos.Accounting.ExtraFeeLines;

namespace RentAll.Api.Dtos.Reservations.Reservations;

public class ReservationResponseDto
{
    public Guid ReservationId { get; set; }
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public string OfficeName { get; set; } = string.Empty;
    public string ReservationCode { get; set; } = string.Empty;
    public Guid? AgentId { get; set; }
    public Guid PropertyId { get; set; }
    public int NoticeStatusId { get; set; }
    public List<Guid> ContactIds { get; set; } = new List<Guid>();
    public string ContactName { get; set; } = string.Empty;
    public Guid? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public int ReservationTypeId { get; set; }
    public int ReservationStatusId { get; set; }
    public int ReservationNoticeId { get; set; }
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
    public int BillingMethodId { get; set; }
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
    public List<ExtraFeeLineResponseDto> ExtraFeeLines { get; set; } = new List<ExtraFeeLineResponseDto>();
    public bool AllowExtensions { get; set; }
    public bool BilledToEmployer { get; set; }
    public bool CollapseCharges { get; set; }
    public int InvoiceMethodId { get; set; }
    public int CurrencyId { get; set; }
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

    public int CurrentInvoiceNo { get; set; }
    /// <summary>Number saved a card for this reservation (the token itself is not sent).</summary>
    public bool HasNumberCardOnFile { get; set; }
    /// <summary>The tenant contact has a bank account saved with Number (ACH consent); set by the controller.</summary>
    public bool HasNumberBankOnFile { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset ModifiedOn { get; set; }
    public Guid ModifiedBy { get; set; }

    public ReservationResponseDto(Reservation reservation)
    {
        ReservationId = reservation.ReservationId;
        OrganizationId = reservation.OrganizationId;
        OfficeId = reservation.OfficeId;
        OfficeName = reservation.OfficeName;
        ReservationCode = reservation.ReservationCode;
        AgentId = reservation.AgentId;
        PropertyId = reservation.PropertyId;
        NoticeStatusId = reservation.NoticeStatusId;
        ContactIds = reservation.ContactIds;
        ContactName = reservation.ContactName;
        CompanyId = reservation.CompanyId;
        CompanyName = reservation.CompanyName;
        ReservationTypeId = (int)reservation.ReservationType;
        ReservationStatusId = (int)reservation.ReservationStatus;
        ReservationNoticeId = (int)reservation.ReservationNotice;
        NumberOfPeople = reservation.NumberOfPeople;
        TenantName = reservation.TenantName;
        ReferenceNo = reservation.ReferenceNo;
        ExternalRefNo = reservation.ExternalRefNo;
        ArrivalDate = reservation.ArrivalDate;
        DepartureDate = reservation.DepartureDate;
        BillingStartDate = reservation.BillingStartDate;
        BillingEndDate = reservation.BillingEndDate;
        CheckInTimeId = (int)reservation.CheckInTime;
        CheckOutTimeId = (int)reservation.CheckOutTime;
        LockBoxCode = reservation.LockBoxCode;
        UnitTenantCode = reservation.UnitTenantCode;
        GarageCode = reservation.GarageCode;
        BillingMethodId = (int)reservation.BillingMethod;
        ProrateTypeId = (int)reservation.ProrateType;
        BillingTypeId = (int)reservation.BillingType;
        BillingRate = reservation.BillingRate;
        Deposit = reservation.Deposit;
        DepositTypeId = (int)reservation.DepositType;
        DepositReturned = reservation.DepositReturned;
        PaymentProcessed = reservation.PaymentProcessed;
        DepartureFee = reservation.DepartureFee;
        PropertyProtectionFee = reservation.PropertyProtectionFee;
        AdministrativeFee = reservation.AdministrativeFee;
        ApplicationFee = reservation.ApplicationFee;
        MonthlyUtilityAllowance = reservation.MonthlyUtilityAllowance;
        HasPets = reservation.HasPets;
        PetFee = reservation.PetFee;
        PetSecurityDeposit = reservation.PetSecurityDeposit;
        NumberOfPets = reservation.NumberOfPets;
        PetDescription = reservation.PetDescription;
        TenantPaysPets = reservation.TenantPaysPets;
        MaidService = reservation.MaidService;
        MaidServiceFee = reservation.MaidServiceFee;
        FrequencyId = (int)reservation.Frequency;
        MaidStartDate = reservation.MaidStartDate;
        MaidUserId = reservation.MaidUserId;
        TenantPaysMaid = reservation.TenantPaysMaid;
        ReferralFee = reservation.ReferralFee;
        ReferralMethodId = (int)reservation.ReferralMethod;
        ReferralPercentage = reservation.ReferralPercentage;
        ReferralFlatRate = reservation.ReferralFlatRate;
        Taxes = reservation.Taxes;
        Notes = reservation.Notes;
        ExtraFeeLines = reservation.ExtraFeeLines.Select(line => new ExtraFeeLineResponseDto(line)).ToList();
        AllowExtensions = reservation.AllowExtensions;
        BilledToEmployer = reservation.BilledToEmployer;
        CollapseCharges = reservation.CollapseCharges;
        InvoiceMethodId = (int)reservation.InvoiceMethod;
        CurrencyId = (int)reservation.Currency;
        OverrideOwnerPayout = reservation.OverrideOwnerPayout;
        ManagementFeeTypeId = reservation.ManagementFeeType.HasValue ? (int)reservation.ManagementFeeType.Value : null;
        FlatRateAmount = reservation.FlatRateAmount;
        RevenueSplitOwner = reservation.RevenueSplitOwner;
        RevenueSplitOffice = reservation.RevenueSplitOffice;
        aCleanerUserId = reservation.aCleanerUserId;
        aCleaningDate = reservation.aCleaningDate;
        aCarpetUserId = reservation.aCarpetUserId;
        aCarpetDate = reservation.aCarpetDate;
        aInspectorUserId = reservation.aInspectorUserId;
        aInspectingDate = reservation.aInspectingDate;
        dCleanerUserId = reservation.dCleanerUserId;
        dCleaningDate = reservation.dCleaningDate;
        dCarpetUserId = reservation.dCarpetUserId;
        dCarpetDate = reservation.dCarpetDate;
        dInspectorUserId = reservation.dInspectorUserId;
        dInspectingDate = reservation.dInspectingDate;
        CurrentInvoiceNo = reservation.CurrentInvoiceNo;
        HasNumberCardOnFile = reservation.NumberConsentId is > 0;
        IsActive = reservation.IsActive;
        CreatedOn = reservation.CreatedOn;
        CreatedBy = reservation.CreatedBy;
        ModifiedOn = reservation.ModifiedOn;
        ModifiedBy = reservation.ModifiedBy;
    }
}
