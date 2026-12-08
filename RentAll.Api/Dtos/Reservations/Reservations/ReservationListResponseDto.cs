namespace RentAll.Api.Dtos.Reservations.Reservations;

public class ReservationListResponseDto
{
    public Guid ReservationId { get; set; }
    public string ReservationCode { get; set; } = string.Empty;
    public string? ExternalRefNo { get; set; }
    public Guid PropertyId { get; set; }
    public string PropertyCode { get; set; } = string.Empty;
    public int NoticeStatusId { get; set; }
    public int OfficeId { get; set; }
    public string OfficeName { get; set; } = string.Empty;
    public Guid ContactId { get; set; }
    public string ContactName { get; set; } = string.Empty;
    public Guid? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public string TenantName { get; set; } = string.Empty;
    public string? AgentCode { get; set; }
    public decimal MonthlyRate { get; set; }
    public decimal DailyRate { get; set; }
    public decimal BillingRate { get; set; }
    public int BillingTypeId { get; set; }
    public int BillingMethodId { get; set; }
    public int CurrencyId { get; set; }
    public DateOnly ArrivalDate { get; set; }
    public DateOnly DepartureDate { get; set; }
    public int ReservationTypeId { get; set; }
    public int ReservationStatusId { get; set; }
    public int ReservationNoticeId { get; set; }
    public bool HasPets { get; set; }
    public Guid? MaidUserId { get; set; }
    public DateOnly? MaidStartDate { get; set; }
    public int FrequencyId { get; set; }
    public decimal MaidServiceFee { get; set; }
    public bool OverrideOwnerPayout { get; set; }
    public int? ManagementFeeTypeId { get; set; }
    public decimal? FlatRateAmount { get; set; }
    public decimal? RevenueSplitOwner { get; set; }
    public int CurrentInvoiceNo { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedOn { get; set; }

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

    public ReservationListResponseDto(ReservationList reservationList)
    {
        ReservationId = reservationList.ReservationId;
        ReservationCode = reservationList.ReservationCode;
        ExternalRefNo = reservationList.ExternalRefNo;
        PropertyId = reservationList.PropertyId;
        PropertyCode = reservationList.PropertyCode;
        NoticeStatusId = reservationList.NoticeStatusId;
        OfficeId = reservationList.OfficeId;
        OfficeName = reservationList.OfficeName;
        ContactId = reservationList.ContactId;
        ContactName = reservationList.ContactName;
        CompanyId = reservationList.CompanyId;
        TenantName = reservationList.TenantName;
        CompanyName = reservationList.CompanyName;
        AgentCode = reservationList.AgentCode;
        MonthlyRate = reservationList.MonthlyRate;
        DailyRate = reservationList.DailyRate;
        BillingRate = reservationList.BillingRate;
        BillingTypeId = reservationList.BillingTypeId;
        BillingMethodId = reservationList.BillingMethodId;
        CurrencyId = reservationList.CurrencyId;
        ArrivalDate = reservationList.ArrivalDate;
        DepartureDate = reservationList.DepartureDate;
        ReservationTypeId = (int)reservationList.ReservationType;
        ReservationStatusId = (int)reservationList.ReservationStatus;
        ReservationNoticeId = (int)reservationList.ReservationNotice;
        CurrentInvoiceNo = reservationList.CurrentInvoiceNo;
        HasPets = reservationList.HasPets;
        MaidUserId = reservationList.MaidUserId;
        MaidStartDate = reservationList.MaidStartDate;
        FrequencyId = (int)reservationList.Frequency;
        MaidServiceFee = reservationList.MaidServiceFee;
        OverrideOwnerPayout = reservationList.OverrideOwnerPayout;
        ManagementFeeTypeId = reservationList.ManagementFeeType.HasValue ? (int)reservationList.ManagementFeeType.Value : null;
        FlatRateAmount = reservationList.FlatRateAmount;
        RevenueSplitOwner = reservationList.RevenueSplitOwner;
        IsActive = reservationList.IsActive;
        CreatedOn = reservationList.CreatedOn;
        aCleanerUserId = reservationList.aCleanerUserId;
        aCleaningDate = reservationList.aCleaningDate;
        aCarpetUserId = reservationList.aCarpetUserId;
        aCarpetDate = reservationList.aCarpetDate;
        aInspectorUserId = reservationList.aInspectorUserId;
        aInspectingDate = reservationList.aInspectingDate;
        dCleanerUserId = reservationList.dCleanerUserId;
        dCleaningDate = reservationList.dCleaningDate;
        dCarpetUserId = reservationList.dCarpetUserId;
        dCarpetDate = reservationList.dCarpetDate;
        dInspectorUserId = reservationList.dInspectorUserId;
        dInspectingDate = reservationList.dInspectingDate;
    }
}
