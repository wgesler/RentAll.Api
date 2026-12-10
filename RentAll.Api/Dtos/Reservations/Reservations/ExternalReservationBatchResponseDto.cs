namespace RentAll.Api.Dtos.Reservations.Reservations;

public class ExternalReservationBatchItemResultDto
{
    public int Index { get; set; }
    public string PropertyCode { get; set; } = string.Empty;
    public string? ReferenceNo { get; set; }
    public string? ExternalRefNo { get; set; }
    public string? ReservationCode { get; set; }
    public bool Success { get; set; }
    public bool Updated { get; set; }
    public string? ErrorMessage { get; set; }
    public ExternalReservationExportItemDto? Reservation { get; set; }
}

public class ExternalReservationBatchResponseDto
{
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public List<ExternalReservationBatchItemResultDto> Results { get; set; } = [];
}

public class ExternalReservationListResponseDto
{
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public List<ExternalReservationExportItemDto> Reservations { get; set; } = [];
}

// A saved reservation as the client sees it: request field names, no internal ids or contact details.
public class ExternalReservationExportItemDto
{
    public string ReservationCode { get; set; } = string.Empty;
    public string? ExternalRefNo { get; set; }
    public string PropertyCode { get; set; } = string.Empty;
    public string? ReferenceNo { get; set; }
    public string? ContactName { get; set; }
    public string? CompanyName { get; set; }
    public int ReservationTypeId { get; set; }
    public int ReservationStatusId { get; set; }
    public int ReservationNoticeId { get; set; }
    public string? TenantName { get; set; }
    public int NumberOfPeople { get; set; }
    public DateOnly ArrivalDate { get; set; }
    public DateOnly DepartureDate { get; set; }
    public DateOnly? BillingStartDate { get; set; }
    public DateOnly? BillingEndDate { get; set; }
    public int CheckInTimeId { get; set; }
    public int CheckOutTimeId { get; set; }
    public string? LockBoxCode { get; set; }
    public string? UnitTenantCode { get; set; }
    public string? GarageCode { get; set; }
    public int BillingTypeId { get; set; }
    public decimal BillingRate { get; set; }
    public int BillingMethodId { get; set; }
    public int ProrateTypeId { get; set; }
    public int DepositTypeId { get; set; }
    public decimal Deposit { get; set; }
    public decimal DepartureFee { get; set; }
    public decimal PropertyProtectionFee { get; set; }
    public decimal AdministrativeFee { get; set; }
    public decimal ApplicationFee { get; set; }
    public decimal MonthlyUtilityAllowance { get; set; }
    public decimal Taxes { get; set; }
    public bool HasPets { get; set; }
    public decimal PetFee { get; set; }
    public decimal PetSecurityDeposit { get; set; }
    public int NumberOfPets { get; set; }
    public string? PetDescription { get; set; }
    public bool MaidService { get; set; }
    public decimal MaidServiceFee { get; set; }
    public int FrequencyId { get; set; }
    public DateOnly? MaidStartDate { get; set; }
    public bool AllowExtensions { get; set; }
    public bool BilledToEmployer { get; set; }
    public bool CollapseCharges { get; set; }
    public int InvoiceMethodId { get; set; }
    public DateOnly? aCleaningDate { get; set; }
    public DateOnly? aCarpetDate { get; set; }
    public DateOnly? aInspectingDate { get; set; }
    public DateOnly? dCleaningDate { get; set; }
    public DateOnly? dCarpetDate { get; set; }
    public DateOnly? dInspectingDate { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; }
    public List<ExternalReservationExtraFeeExportDto> ExtraFeeLines { get; set; } = [];

    public static ExternalReservationExportItemDto FromReservation(Reservation reservation) => new()
    {
        ReservationCode = reservation.ReservationCode,
        ExternalRefNo = string.IsNullOrWhiteSpace(reservation.ExternalRefNo) ? null : reservation.ExternalRefNo.Trim(),
        PropertyCode = reservation.PropertyCode,
        ReferenceNo = string.IsNullOrWhiteSpace(reservation.ReferenceNo) ? null : reservation.ReferenceNo.Trim(),
        ContactName = string.IsNullOrWhiteSpace(reservation.ContactName) ? null : reservation.ContactName,
        CompanyName = string.IsNullOrWhiteSpace(reservation.CompanyName) ? null : reservation.CompanyName,
        ReservationTypeId = (int)reservation.ReservationType,
        ReservationStatusId = (int)reservation.ReservationStatus,
        ReservationNoticeId = (int)reservation.ReservationNotice,
        TenantName = reservation.TenantName,
        NumberOfPeople = reservation.NumberOfPeople,
        ArrivalDate = reservation.ArrivalDate,
        DepartureDate = reservation.DepartureDate,
        BillingStartDate = reservation.BillingStartDate,
        BillingEndDate = reservation.BillingEndDate,
        CheckInTimeId = (int)reservation.CheckInTime,
        CheckOutTimeId = (int)reservation.CheckOutTime,
        LockBoxCode = reservation.LockBoxCode,
        UnitTenantCode = reservation.UnitTenantCode,
        GarageCode = reservation.GarageCode,
        BillingTypeId = (int)reservation.BillingType,
        BillingRate = reservation.BillingRate,
        BillingMethodId = (int)reservation.BillingMethod,
        ProrateTypeId = (int)reservation.ProrateType,
        DepositTypeId = (int)reservation.DepositType,
        Deposit = reservation.Deposit,
        DepartureFee = reservation.DepartureFee,
        PropertyProtectionFee = reservation.PropertyProtectionFee,
        AdministrativeFee = reservation.AdministrativeFee,
        ApplicationFee = reservation.ApplicationFee,
        MonthlyUtilityAllowance = reservation.MonthlyUtilityAllowance,
        Taxes = reservation.Taxes,
        HasPets = reservation.HasPets,
        PetFee = reservation.PetFee,
        PetSecurityDeposit = reservation.PetSecurityDeposit,
        NumberOfPets = reservation.NumberOfPets,
        PetDescription = reservation.PetDescription,
        MaidService = reservation.MaidService,
        MaidServiceFee = reservation.MaidServiceFee,
        FrequencyId = (int)reservation.Frequency,
        MaidStartDate = reservation.MaidService ? reservation.MaidStartDate : null,
        AllowExtensions = reservation.AllowExtensions,
        BilledToEmployer = reservation.BilledToEmployer,
        CollapseCharges = reservation.CollapseCharges,
        InvoiceMethodId = (int)reservation.InvoiceMethod,
        aCleaningDate = reservation.aCleaningDate,
        aCarpetDate = reservation.aCarpetDate,
        aInspectingDate = reservation.aInspectingDate,
        dCleaningDate = reservation.dCleaningDate,
        dCarpetDate = reservation.dCarpetDate,
        dInspectingDate = reservation.dInspectingDate,
        Notes = string.IsNullOrWhiteSpace(reservation.Notes) ? null : reservation.Notes,
        IsActive = reservation.IsActive,
        ExtraFeeLines = (reservation.ExtraFeeLines ?? []).Select(line => new ExternalReservationExtraFeeExportDto
        {
            FeeDescription = line.FeeDescription,
            FeeAmount = line.FeeAmount,
            FeeFrequencyId = (int)line.FeeFrequency,
            CostCodeId = line.CostCodeId
        }).ToList()
    };
}

public class ExternalReservationExtraFeeExportDto
{
    public string FeeDescription { get; set; } = string.Empty;
    public decimal FeeAmount { get; set; }
    public int FeeFrequencyId { get; set; }
    public int CostCodeId { get; set; }
}
