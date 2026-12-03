using RentAll.Domain.Models.Common;

namespace RentAll.Api.Dtos.Organizations.Offices;

public class OfficeUpdateDto
{
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public string OfficeCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Address1 { get; set; } = string.Empty;
    public string? Address2 { get; set; }
    public string? Suite { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Zip { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? Fax { get; set; }
    public string? Website { get; set; }
    public string? PropertyLink { get; set; }
    public string? LogoPath { get; set; }
    public string? MaintenanceEmail { get; set; }
    public string? AfterHoursPhone { get; set; }
    public string? AfterHoursInstructions { get; set; }
    public int IrsMethodTypeId { get; set; }
    public bool UseDailyOnResBoard { get; set; }
    public bool UseStrictOnTickets { get; set; }
    public bool UseExternalRefNo { get; set; }
    public bool PetFeeTimesNoDogs { get; set; }
    public bool SortPropertiesNumerically { get; set; }
    public bool ExcludeInvoiceFromSubject { get; set; }
    public int DaysToRefundDeposit { get; set; }
    public decimal DefaultDeposit { get; set; }
    public decimal DefaultSdw { get; set; }
    public decimal DefaultKeyFee { get; set; }
    public decimal UndisclosedPetFee { get; set; }
    public decimal MinimumSmokingFee { get; set; }
    public decimal UtilityOneBed { get; set; }
    public decimal UtilityTwoBed { get; set; }
    public decimal UtilityThreeBed { get; set; }
    public decimal UtilityFourBed { get; set; }
    public decimal UtilityHouse { get; set; }
    public decimal MaidOneBed { get; set; }
    public decimal MaidTwoBed { get; set; }
    public decimal MaidThreeBed { get; set; }
    public decimal MaidFourBed { get; set; }
    public decimal MaidHouse { get; set; }
    public decimal ParkingLowEnd { get; set; }
    public decimal ParkingHighEnd { get; set; }
    public int? DefaultMarkup { get; set; }
    public int? DefaultRevenueSplitOwner { get; set; }
    public int? DefaultRevenueSplitOffice { get; set; }
    public decimal? DefaultWorkingCapitalBalance { get; set; }
    public decimal? DefaultHourlyLaborCost { get; set; }
    public decimal? DefaultLinenTowelOneBed { get; set; }
    public decimal? DefaultLinenTowelTwoBed { get; set; }
    public decimal? DefaultLinenTowelThreeBed { get; set; }
    public decimal? DefaultLinenTowelFourBed { get; set; }
    public decimal? DefaultOnlineFee { get; set; }
    public decimal? DefaultOnlineClean { get; set; }
    public decimal? DefaultOfflineFee { get; set; }
    public int? FurnishedRentChargeCcId { get; set; }
    public int? FurnishedRentExpenseCcId { get; set; }
    public int? UnfurnishedRentChargeCcId { get; set; }
    public int? UnfurnishedRentExpenseCcId { get; set; }
    public int? MaidServiceChargeCcId { get; set; }
    public int? MaidServiceExpenseCcId { get; set; }
    public int? ParkingChargeCcId { get; set; }
    public int? ParkingExpenseCcId { get; set; }
    public int? DepartureFeeCcId { get; set; }
    public int? PetFeeCcId { get; set; }
    public int? ApplicationFeeCcId { get; set; }
    public int? AdministrativeFeeCcId { get; set; }
    public int? SecurityDepositCcId { get; set; }
    public int? SecurityDepositWaiverCcId { get; set; }
    public int? CreditCardSurchargeCcId { get; set; }
    public string? QuotePreface { get; set; }
    public string? QuoteSuffix { get; set; }
    public string? QuoteDisclaimer { get; set; }
    public bool QuotePropertyCode { get; set; }
    public bool QuotePetFee { get; set; }
    public bool QuoteDepartureFee { get; set; }
    public bool QuoteMaidFee { get; set; }
    public Guid? DocuSignApiAccountId { get; set; }
    public string? DocuSignBaseUri { get; set; }
    public int? QbNameTypeId { get; set; }
    public int? QbClassTypeId { get; set; }
    public string? EmailListForReservations { get; set; }
    public FileDetails? FileDetails { get; set; }
    public bool IsInternational { get; set; }
    public bool IsActive { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid(bool requireManagementContact = true)
    {
        if (OrganizationId == Guid.Empty)
            return (false, "OrganizationId is required");

        if (OfficeId <= 0)
            return (false, "Office ID is required");

        if (string.IsNullOrWhiteSpace(OfficeCode))
            return (false, "Office Code is required");

        if (string.IsNullOrWhiteSpace(Name))
            return (false, "Name is required");

        if (string.IsNullOrWhiteSpace(Address1))
            return (false, "Address1 is required");

        if (string.IsNullOrWhiteSpace(Phone))
            return (false, "Phone is required");

        if (!IsInternational && string.IsNullOrWhiteSpace(City))
            return (false, "City is required");

        if (!IsInternational && string.IsNullOrWhiteSpace(State))
            return (false, "State is required");

        if (!IsInternational && string.IsNullOrWhiteSpace(Zip))
            return (false, "Zip is required");

        if (requireManagementContact && string.IsNullOrWhiteSpace(MaintenanceEmail))
            return (false, "MaintenanceEmail is required");

        if (requireManagementContact && string.IsNullOrWhiteSpace(AfterHoursPhone))
            return (false, "AfterHoursPhone is required");

        if (FurnishedRentChargeCcId.HasValue && FurnishedRentChargeCcId.Value <= 0)
            return (false, "FurnishedRentChargeCcId must be greater than 0 when provided");

        if (FurnishedRentExpenseCcId.HasValue && FurnishedRentExpenseCcId.Value <= 0)
            return (false, "FurnishedRentExpenseCcId must be greater than 0 when provided");

        if (UnfurnishedRentChargeCcId.HasValue && UnfurnishedRentChargeCcId.Value <= 0)
            return (false, "UnfurnishedRentChargeCcId must be greater than 0 when provided");

        if (UnfurnishedRentExpenseCcId.HasValue && UnfurnishedRentExpenseCcId.Value <= 0)
            return (false, "UnfurnishedRentExpenseCcId must be greater than 0 when provided");

        if (MaidServiceChargeCcId.HasValue && MaidServiceChargeCcId.Value <= 0)
            return (false, "MaidServiceChargeCcId must be greater than 0 when provided");

        if (MaidServiceExpenseCcId.HasValue && MaidServiceExpenseCcId.Value <= 0)
            return (false, "MaidServiceExpenseCcId must be greater than 0 when provided");

        if (ParkingChargeCcId.HasValue && ParkingChargeCcId.Value <= 0)
            return (false, "ParkingChargeCcId must be greater than 0 when provided");

        if (ParkingExpenseCcId.HasValue && ParkingExpenseCcId.Value <= 0)
            return (false, "ParkingExpenseCcId must be greater than 0 when provided");

        if (DepartureFeeCcId.HasValue && DepartureFeeCcId.Value <= 0)
            return (false, "DepartureFeeCcId must be greater than 0 when provided");

        if (PetFeeCcId.HasValue && PetFeeCcId.Value <= 0)
            return (false, "PetFeeCcId must be greater than 0 when provided");

        if (ApplicationFeeCcId.HasValue && ApplicationFeeCcId.Value <= 0)
            return (false, "ApplicationFeeCcId must be greater than 0 when provided");

        if (AdministrativeFeeCcId.HasValue && AdministrativeFeeCcId.Value <= 0)
            return (false, "AdministrativeFeeCcId must be greater than 0 when provided");

        if (SecurityDepositCcId.HasValue && SecurityDepositCcId.Value <= 0)
            return (false, "SecurityDepositCcId must be greater than 0 when provided");

        if (SecurityDepositWaiverCcId.HasValue && SecurityDepositWaiverCcId.Value <= 0)
            return (false, "SecurityDepositWaiverCcId must be greater than 0 when provided");

        if (CreditCardSurchargeCcId.HasValue && CreditCardSurchargeCcId.Value <= 0)
            return (false, "CreditCardSurchargeCcId must be greater than 0 when provided");

        if (!Enum.IsDefined(typeof(IRSMethodType), IrsMethodTypeId))
            return (false, $"Invalid IrsMethodTypeId value: {IrsMethodTypeId}");

        if (QbNameTypeId.HasValue && !Enum.IsDefined(typeof(QbNameType), QbNameTypeId.Value))
            return (false, $"Invalid QbNameTypeId value: {QbNameTypeId.Value}");

        if (QbClassTypeId.HasValue && !Enum.IsDefined(typeof(QbClassType), QbClassTypeId.Value))
            return (false, $"Invalid QbClassTypeId value: {QbClassTypeId.Value}");

        return (true, null);
    }

    public Office ToModel()
    {
        return new Office
        {
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            OfficeCode = OfficeCode,
            Name = Name,
            Address1 = Address1,
            Address2 = Address2,
            Suite = Suite,
            City = City,
            State = State,
            Zip = Zip,
            Phone = Phone,
            Fax = Fax,
            Website = Website,
            PropertyLink = string.IsNullOrWhiteSpace(PropertyLink) ? null : PropertyLink.Trim(),
            LogoPath = LogoPath,
            MaintenanceEmail = MaintenanceEmail,
            AfterHoursPhone = AfterHoursPhone,
            AfterHoursInstructions = AfterHoursInstructions,
            IrsMethodType = (IRSMethodType)IrsMethodTypeId,
            UseDailyOnResBoard = UseDailyOnResBoard,
            UseStrictOnTickets = UseStrictOnTickets,
            UseExternalRefNo = UseExternalRefNo,
            PetFeeTimesNoDogs = PetFeeTimesNoDogs,
            SortPropertiesNumerically = SortPropertiesNumerically,
            ExcludeInvoiceFromSubject = ExcludeInvoiceFromSubject,
            DaysToRefundDeposit = DaysToRefundDeposit,
            DefaultDeposit = DefaultDeposit,
            DefaultSdw = DefaultSdw,
            DefaultKeyFee = DefaultKeyFee,
            UndisclosedPetFee = UndisclosedPetFee,
            MinimumSmokingFee = MinimumSmokingFee,
            UtilityOneBed = UtilityOneBed,
            UtilityTwoBed = UtilityTwoBed,
            UtilityThreeBed = UtilityThreeBed,
            UtilityFourBed = UtilityFourBed,
            UtilityHouse = UtilityHouse,
            MaidOneBed = MaidOneBed,
            MaidTwoBed = MaidTwoBed,
            MaidThreeBed = MaidThreeBed,
            MaidFourBed = MaidFourBed,
            MaidHouse = MaidHouse,
            ParkingLowEnd = ParkingLowEnd,
            ParkingHighEnd = ParkingHighEnd,
            DefaultMarkup = DefaultMarkup,
            DefaultRevenueSplitOwner = DefaultRevenueSplitOwner,
            DefaultRevenueSplitOffice = DefaultRevenueSplitOffice,
            DefaultWorkingCapitalBalance = DefaultWorkingCapitalBalance,
            DefaultHourlyLaborCost = DefaultHourlyLaborCost,
            DefaultLinenTowelOneBed = DefaultLinenTowelOneBed,
            DefaultLinenTowelTwoBed = DefaultLinenTowelTwoBed,
            DefaultLinenTowelThreeBed = DefaultLinenTowelThreeBed,
            DefaultLinenTowelFourBed = DefaultLinenTowelFourBed,
            DefaultOnlineFee = DefaultOnlineFee,
            DefaultOnlineClean = DefaultOnlineClean,
            DefaultOfflineFee = DefaultOfflineFee,
            FurnishedRentChargeCcId = FurnishedRentChargeCcId,
            FurnishedRentExpenseCcId = FurnishedRentExpenseCcId,
            UnfurnishedRentChargeCcId = UnfurnishedRentChargeCcId,
            UnfurnishedRentExpenseCcId = UnfurnishedRentExpenseCcId,
            MaidServiceChargeCcId = MaidServiceChargeCcId,
            MaidServiceExpenseCcId = MaidServiceExpenseCcId,
            ParkingChargeCcId = ParkingChargeCcId,
            ParkingExpenseCcId = ParkingExpenseCcId,
            DepartureFeeCcId = DepartureFeeCcId,
            PetFeeCcId = PetFeeCcId,
            ApplicationFeeCcId = ApplicationFeeCcId,
            AdministrativeFeeCcId = AdministrativeFeeCcId,
            SecurityDepositCcId = SecurityDepositCcId,
            SecurityDepositWaiverCcId = SecurityDepositWaiverCcId,
            CreditCardSurchargeCcId = CreditCardSurchargeCcId,
            QuotePreface = QuotePreface,
            QuoteSuffix = QuoteSuffix,
            QuoteDisclaimer = QuoteDisclaimer,
            QuotePropertyCode = QuotePropertyCode,
            QuotePetFee = QuotePetFee,
            QuoteDepartureFee = QuoteDepartureFee,
            QuoteMaidFee = QuoteMaidFee,
            DocuSignApiAccountId = DocuSignApiAccountId,
            DocuSignBaseUri = DocuSignBaseUri,
            QbNameType = QbNameTypeId.HasValue ? (QbNameType)QbNameTypeId.Value : null,
            QbClassType = QbClassTypeId.HasValue ? (QbClassType)QbClassTypeId.Value : null,
            EmailListForReservations = EmailListForReservations,
            IsInternational = IsInternational,
            IsActive = IsActive
        };
    }
}
