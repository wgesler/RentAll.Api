using RentAll.Api.Dtos.Accounting.ExtraFeeLines;

namespace RentAll.Api.Dtos.Reservations.Reservations;

public class UpdateReservationDto
{
    public Guid ReservationId { get; set; }
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public string ReservationCode { get; set; } = string.Empty;
    public Guid? AgentId { get; set; }
    public Guid PropertyId { get; set; }
    public List<Guid> ContactIds { get; set; } = new List<Guid>();
    public Guid? CompanyId { get; set; }
    public int ReservationTypeId { get; set; }
    public int ReservationStatusId { get; set; }
    public int ReservationNoticeId { get; set; }
    public int NumberOfPeople { get; set; }
    public string? TenantName { get; set; }
    public string? ReferenceNo { get; set; }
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
    public List<UpdateExtraFeeLineDto> ExtraFeeLines { get; set; } = new List<UpdateExtraFeeLineDto>();
    public bool AllowExtensions { get; set; }
    public bool BilledToEmployer { get; set; }
    public bool CollapseCharges { get; set; }
    public int? InvoiceMethodId { get; set; }
    public int CurrencyId { get; set; } = (int)Currency.Usd;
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

    public (bool IsValid, string? ErrorMessage) IsValid(PropertyLeaseType? propertyLeaseType = null)
    {
        if (ReservationId == Guid.Empty)
            return (false, "ReservationId is required");

        if (OrganizationId == Guid.Empty)
            return (false, "OrganizationId is required");

        if (OfficeId <= 0)
            return (false, "OfficeId is required");

        if (PropertyId == Guid.Empty)
            return (false, "PropertyId is required");

        if (string.IsNullOrWhiteSpace(ReservationCode))
            return (false, "ReservationCode is required");

        if (string.IsNullOrWhiteSpace(TenantName))
            return (false, "TenantName is required");

        if (TenantName.Trim().Length > 200)
            return (false, "TenantName must be 200 characters or fewer");

        if (ContactIds == null || !ContactIds.Any())
            return (false, "At least one ContactId is required");

        if (ContactIds.Any(id => id == Guid.Empty))
            return (false, "ContactId values must be non-empty");

        if (ArrivalDate >= DepartureDate)
            return (false, "DepartureDate must be after ArrivalDate");

        if (BillingStartDate.HasValue && BillingEndDate.HasValue && BillingStartDate.Value >= BillingEndDate.Value)
            return (false, "BillingEndDate must be after BillingStartDate");

        if (BillingRate < 0)
            return (false, "BillingRate must be zero or greater");

        if (NumberOfPeople < 0)
            return (false, "NumberOfPeople must be zero or greater");

        if (!Enum.IsDefined(typeof(ReservationType), ReservationTypeId))
            return (false, $"Invalid ReservationTypeId value: {ReservationTypeId}");

        if (!Enum.IsDefined(typeof(ReservationStatus), ReservationStatusId))
            return (false, $"Invalid ReservationStatusId value: {ReservationStatusId}");

        if (!Enum.IsDefined(typeof(ReservationNotice), ReservationNoticeId))
            return (false, $"Invalid ReservationNoticeId value: {ReservationNoticeId}");

        if (!Enum.IsDefined(typeof(CheckInTime), CheckInTimeId))
            return (false, $"Invalid CheckInTimeId value: {CheckInTimeId}");

        if (!Enum.IsDefined(typeof(CheckOutTime), CheckOutTimeId))
            return (false, $"Invalid CheckOutTimeId value: {CheckOutTimeId}");

        if (!Enum.IsDefined(typeof(BillingMethod), BillingMethodId))
            return (false, $"Invalid BillingMethodId value: {BillingMethodId}");

        if (!Enum.IsDefined(typeof(ProrateType), ProrateTypeId))
            return (false, $"Invalid ProrateTypeId value: {ProrateTypeId}");

        if (!Enum.IsDefined(typeof(BillingType), BillingTypeId))
            return (false, $"Invalid BillingTypeId value: {BillingTypeId}");

        if (InvoiceMethodId.HasValue && !Enum.IsDefined(typeof(InvoiceMethod), InvoiceMethodId.Value))
            return (false, $"Invalid InvoiceMethodId value: {InvoiceMethodId}");

        if (!Enum.IsDefined(typeof(Currency), CurrencyId))
            return (false, $"Invalid CurrencyId value: {CurrencyId}");

        if (!Enum.IsDefined(typeof(DepositType), DepositTypeId))
            return (false, $"Invalid DepositTypeId value: {DepositTypeId}");

        if (!Enum.IsDefined(typeof(FrequencyType), FrequencyId))
            return (false, $"Invalid FrequencyId value: {FrequencyId}");

        if (!Enum.IsDefined(typeof(ReferralMethodType), ReferralMethodId))
            return (false, $"Invalid ReferralMethodId value: {ReferralMethodId}");

        var referralLeaseCheck = ReservationReferralValidation.ValidateReferralFeeForPropertyLease(ReferralFee, propertyLeaseType);
        if (!referralLeaseCheck.IsValid)
            return referralLeaseCheck;

        if (ReferralFee)
        {
            if (ReferralMethodId == (int)ReferralMethodType.None)
                return (false, "ReferralMethodId is required when ReferralFee is enabled");

            var hasReferralPercentage = ReferralPercentage > 0;
            var hasReferralFlatRate = ReferralFlatRate > 0;
            if (hasReferralPercentage && hasReferralFlatRate)
                return (false, "Referral Percentage and Referral Flat Rate cannot both be set");
            if (!hasReferralPercentage && !hasReferralFlatRate)
                return (false, "Referral Percentage or Referral Flat Rate is required when ReferralFee is enabled");
        }

        if (OverrideOwnerPayout)
        {
            if (ManagementFeeTypeId.HasValue && !Enum.IsDefined(typeof(ManagementFeeType), ManagementFeeTypeId.Value))
                return (false, $"Invalid ManagementFeeType value: {ManagementFeeTypeId.Value}");

            if (FlatRateAmount.HasValue && FlatRateAmount.Value < 0)
                return (false, "FlatRateAmount cannot be negative");

            if (RevenueSplitOwner.HasValue && (RevenueSplitOwner.Value < 0 || RevenueSplitOwner.Value > 100))
                return (false, "RevenueSplitOwner must be between 0 and 100");

            if (RevenueSplitOffice.HasValue && (RevenueSplitOffice.Value < 0 || RevenueSplitOffice.Value > 100))
                return (false, "RevenueSplitOffice must be between 0 and 100");

            if (RevenueSplitOwner.HasValue && RevenueSplitOffice.HasValue
                && Math.Abs(RevenueSplitOwner.Value + RevenueSplitOffice.Value - 100m) > 0.01m)
                return (false, "When both splits are provided, RevenueSplitOwner and RevenueSplitOffice must sum to 100");
        }

        if (ExtraFeeLines != null)
        {
            foreach (var line in ExtraFeeLines)
            {
                var (isValid, errorMessage) = line.IsValid();
                if (!isValid)
                    return (false, $"ExtraFeeLine validation failed: {errorMessage}");
            }
        }

        return (true, null);
    }

    public Reservation ToModel(Guid currentUser, Reservation? existingReservation = null)
    {
        var ownerPayout = ResolveOwnerPayout();
        return new Reservation
        {
            ReservationId = ReservationId,
            OrganizationId = OrganizationId,
            ReservationCode = ReservationCode,
            AgentId = AgentId,
            PropertyId = PropertyId,
            ContactIds = ContactIds,
            CompanyId = CompanyId,
            ReservationType = (ReservationType)ReservationTypeId,
            ReservationStatus = (ReservationStatus)ReservationStatusId,
            ReservationNotice = (ReservationNotice)ReservationNoticeId,
            NumberOfPeople = NumberOfPeople,
            TenantName = TenantName,
            ReferenceNo = ReferenceNo,
            ExternalRefNo = existingReservation?.ExternalRefNo,
            ArrivalDate = ArrivalDate,
            DepartureDate = DepartureDate,
            BillingStartDate = BillingStartDate,
            BillingEndDate = BillingEndDate,
            CheckInTime = (CheckInTime)CheckInTimeId,
            CheckOutTime = (CheckOutTime)CheckOutTimeId,
            LockBoxCode = LockBoxCode,
            UnitTenantCode = UnitTenantCode,
            GarageCode = GarageCode,
            BillingMethod = (BillingMethod)BillingMethodId,
            ProrateType = (ProrateType)ProrateTypeId,
            BillingType = (BillingType)BillingTypeId,
            BillingRate = BillingRate,
            Deposit = Deposit,
            DepositType = (DepositType)DepositTypeId,
            DepositReturned = existingReservation?.DepositReturned ?? DepositReturned,
            PaymentProcessed = existingReservation?.PaymentProcessed ?? PaymentProcessed,
            DepartureFee = DepartureFee,
            PropertyProtectionFee = PropertyProtectionFee,
            AdministrativeFee = AdministrativeFee,
            ApplicationFee = ApplicationFee,
            MonthlyUtilityAllowance = MonthlyUtilityAllowance,
            HasPets = HasPets,
            PetFee = PetFee,
            PetSecurityDeposit = PetSecurityDeposit,
            NumberOfPets = NumberOfPets,
            PetDescription = PetDescription,
            TenantPaysPets = TenantPaysPets,
            MaidService = MaidService,
            MaidServiceFee = MaidServiceFee,
            Frequency = (FrequencyType)FrequencyId,
            MaidStartDate = MaidStartDate,
            MaidUserId = MaidUserId,
            TenantPaysMaid = TenantPaysMaid,
            ReferralFee = ReferralFee,
            ReferralMethod = (ReferralMethodType)ReferralMethodId,
            ReferralPercentage = ReferralPercentage,
            ReferralFlatRate = ReferralFlatRate,
            Taxes = Taxes,
            Notes = Notes,
            ExtraFeeLines = ExtraFeeLines?.Select(dto => dto.ToModel()).ToList() ?? new List<ExtraFeeLine>(),
            AllowExtensions = AllowExtensions,
            BilledToEmployer = BilledToEmployer,
            CollapseCharges = CollapseCharges,
            InvoiceMethod = InvoiceMethodId.HasValue
                ? (InvoiceMethod)InvoiceMethodId.Value
                : existingReservation?.InvoiceMethod ?? InvoiceMethod.Create,
            Currency = (Currency)CurrencyId,
            OverrideOwnerPayout = ownerPayout.Override,
            ManagementFeeType = ownerPayout.FeeType,
            FlatRateAmount = ownerPayout.FlatRateAmount,
            RevenueSplitOwner = ownerPayout.RevenueSplitOwner,
            RevenueSplitOffice = ownerPayout.RevenueSplitOffice,
            aCleanerUserId = aCleanerUserId,
            aCleaningDate = aCleaningDate,
            aCarpetUserId = aCarpetUserId,
            aCarpetDate = aCarpetDate,
            aInspectorUserId = aInspectorUserId,
            aInspectingDate = aInspectingDate,
            dCleanerUserId = dCleanerUserId,
            dCleaningDate = dCleaningDate,
            dCarpetUserId = dCarpetUserId,
            dCarpetDate = dCarpetDate,
            dInspectorUserId = dInspectorUserId,
            dInspectingDate = dInspectingDate,
            IsActive = IsActive,
            ModifiedBy = currentUser
        };
    }

    private (bool Override, ManagementFeeType? FeeType, decimal? FlatRateAmount, decimal? RevenueSplitOwner, decimal? RevenueSplitOffice) ResolveOwnerPayout()
    {
        if (!OverrideOwnerPayout)
            return (false, null, null, null, null);

        var feeType = ManagementFeeTypeId.HasValue && Enum.IsDefined(typeof(ManagementFeeType), ManagementFeeTypeId.Value)
            ? (ManagementFeeType)ManagementFeeTypeId.Value
            : ManagementFeeType.FlatRate;

        if (feeType == ManagementFeeType.Percentage)
            return (true, feeType, null, RevenueSplitOwner, RevenueSplitOffice);
        if (feeType == ManagementFeeType.Minimum)
            return (true, feeType, FlatRateAmount, RevenueSplitOwner, RevenueSplitOffice);
        return (true, ManagementFeeType.FlatRate, FlatRateAmount, null, null);
    }
}
