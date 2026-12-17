using Microsoft.Extensions.Options;
using RentAll.Domain.Configuration;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Models;
using System.Text.Json;

namespace RentAll.Infrastructure.Repositories.Organizations;

public partial class OrganizationRepository : IOrganizationRepository
{
    private readonly string _dbConnectionString;

    public OrganizationRepository(IOptions<AppSettings> appSettings)
    {
        _dbConnectionString = appSettings.Value.DbConnections.Find(o => o.DbName.Equals("rentall", StringComparison.CurrentCultureIgnoreCase))!.ConnectionString;
    }

    private Organization ConvertEntityToModel(OrganizationEntity e)
    {
        return new Organization
        {
            OrganizationId = e.OrganizationId,
            OrganizationCode = e.OrganizationCode,
            Name = e.Name,
            DisplayName = e.DisplayName,
            OrganizationType = (OrganizationType)e.OrganizationTypeId,
            Address1 = e.Address1,
            Address2 = e.Address2,
            Suite = e.Suite,
            City = e.City,
            State = e.State,
            Zip = e.Zip,
            Phone = e.Phone,
            Fax = e.Fax,
            ContactName = e.ContactName,
            ContactEmail = e.ContactEmail,
            Website = e.Website,
            Domain = e.Domain,
            LogoPath = e.LogoPath,
            IsInternational = e.IsInternational,
            CurrentInvoiceNo = e.CurrentInvoiceNo,
            SendGridName = e.SendGridName,
            SuffixKeyName = e.SuffixKeyName,
            IsActive = e.IsActive,
            IsDemo = e.IsDemo,
            SingleOffice = e.SingleOffice,
            CreatedOn = e.CreatedOn,
            CreatedBy = e.CreatedBy,
            ModifiedOn = e.ModifiedOn,
            ModifiedBy = e.ModifiedBy
        };
    }

    #region Offices
    private Office ConvertEntityToModel(OfficeEntity e)
    {
        return new Office
        {
            OrganizationId = e.OrganizationId,
            OfficeId = e.OfficeId,
            OfficeCode = e.OfficeCode,
            Name = e.Name,
            Address1 = e.Address1,
            Address2 = e.Address2,
            Suite = e.Suite,
            City = e.City,
            State = e.State,
            Zip = e.Zip,
            Phone = e.Phone,
            Fax = e.Fax,
            Website = e.Website,
            PropertyLink = e.PropertyLink,
            LogoPath = e.LogoPath,
            MaintenanceEmail = e.MaintenanceEmail,
            AfterHoursPhone = e.AfterHoursPhone,
            AfterHoursInstructions = e.AfterHoursInstructions,
            IrsMethodType = Enum.IsDefined(typeof(IRSMethodType), e.IrsMethodTypeId) ? (IRSMethodType)e.IrsMethodTypeId : IRSMethodType.IrsNetMethod,
            UseDailyOnResBoard = e.UseDailyOnResBoard,
            UseStrictOnTickets = e.UseStrictOnTickets,
            UseExternalRefNo = e.UseExternalRefNo,
            PetFeeTimesNoDogs = e.PetFeeTimesNoDogs,
            SortPropertiesNumerically = e.SortPropertiesNumerically,
            ExcludeInvoiceFromSubject = e.ExcludeInvoiceFromSubject,
            DaysToRefundDeposit = e.DaysToRefundDeposit,
            DefaultDeposit = e.DefaultDeposit,
            DefaultSdw = e.DefaultSdw,
            DefaultKeyFee = e.DefaultKeyFee,
            UndisclosedPetFee = e.UndisclosedPetFee,
            MinimumSmokingFee = e.MinimumSmokingFee,
            UtilityOneBed = e.UtilityOneBed,
            UtilityTwoBed = e.UtilityTwoBed,
            UtilityThreeBed = e.UtilityThreeBed,
            UtilityFourBed = e.UtilityFourBed,
            UtilityHouse = e.UtilityHouse,
            MaidOneBed = e.MaidOneBed,
            MaidTwoBed = e.MaidTwoBed,
            MaidThreeBed = e.MaidThreeBed,
            MaidFourBed = e.MaidFourBed,
            MaidHouse = e.MaidHouse,
            ParkingLowEnd = e.ParkingLowEnd,
            ParkingHighEnd = e.ParkingHighEnd,
            DefaultMarkup = e.DefaultMarkup,
            DefaultRevenueSplitOwner = e.DefaultRevenueSplitOwner,
            DefaultRevenueSplitOffice = e.DefaultRevenueSplitOffice,
            DefaultWorkingCapitalBalance = e.DefaultWorkingCapitalBalance,
            DefaultHourlyLaborCost = e.DefaultHourlyLaborCost,
            DefaultLinenTowelOneBed = e.DefaultLinenTowelOneBed,
            DefaultLinenTowelTwoBed = e.DefaultLinenTowelTwoBed,
            DefaultLinenTowelThreeBed = e.DefaultLinenTowelThreeBed,
            DefaultLinenTowelFourBed = e.DefaultLinenTowelFourBed,
            DefaultOnlineFee = e.DefaultOnlineFee,
            DefaultOnlineClean = e.DefaultOnlineClean,
            DefaultOfflineFee = e.DefaultOfflineFee,
            FurnishedRentChargeCcId = e.FurnishedRentChargeCcId,
            FurnishedRentExpenseCcId = e.FurnishedRentExpenseCcId,
            UnfurnishedRentChargeCcId = e.UnfurnishedRentChargeCcId,
            UnfurnishedRentExpenseCcId = e.UnfurnishedRentExpenseCcId,
            MaidServiceChargeCcId = e.MaidServiceChargeCcId,
            MaidServiceExpenseCcId = e.MaidServiceExpenseCcId,
            ParkingChargeCcId = e.ParkingChargeCcId,
            ParkingExpenseCcId = e.ParkingExpenseCcId,
            DepartureFeeCcId = e.DepartureFeeCcId,
            PetFeeCcId = e.PetFeeCcId,
            ApplicationFeeCcId = e.ApplicationFeeCcId,
            AdministrativeFeeCcId = e.AdministrativeFeeCcId,
            SecurityDepositCcId = e.SecurityDepositCcId,
            SecurityDepositWaiverCcId = e.SecurityDepositWaiverCcId,
            CreditCardSurchargeCcId = e.CreditCardSurchargeCcId,
            QuotePreface = e.QuotePreface,
            QuoteSuffix = e.QuoteSuffix,
            QuoteDisclaimer = e.QuoteDisclaimer,
            QuotePropertyCode = e.QuotePropertyCode,
            QuotePetFee = e.QuotePetFee,
            QuoteDepartureFee = e.QuoteDepartureFee,
            QuoteMaidFee = e.QuoteMaidFee,
            DocuSignApiAccountId = e.DocuSignApiAccountId,
            DocuSignBaseUri = e.DocuSignBaseUri,
            QbNameType = e.QbNameTypeId.HasValue ? (QbNameType)e.QbNameTypeId.Value : null,
            QbClassType = e.QbClassTypeId.HasValue ? (QbClassType)e.QbClassTypeId.Value : null,
            EmailListForReservations = e.EmailListForReservations,
            IsInternational = e.IsInternational,
            IsActive = e.IsActive
        };
    }
    #endregion

    #region Accounting
    private AccountingOffice ConvertEntityToModel(AccountingOfficeEntity e)
    {
        return new AccountingOffice
        {
            OrganizationId = e.OrganizationId,
            OfficeId = e.OfficeId,
            Name = e.Name,
            Address1 = e.Address1,
            Address2 = e.Address2,
            Suite = e.Suite,
            City = e.City,
            State = e.State,
            Zip = e.Zip,
            Phone = e.Phone,
            Fax = e.Fax,
            Email = e.Email,
            Website = e.Website,
            BankName = e.BankName,
            BankRouting = e.BankRouting,
            BankSwiftCode = e.BankSwiftCode,
            BankAddress = e.BankAddress,
            BankPhone = e.BankPhone,
            AccountNo = null,
            AccountNoLastFour = e.AccountNoLastFour,
            AccountChartOfAccountId = e.AccountChartOfAccountId,
            StartMonth = e.StartMonth,
            StartYear = e.StartYear,
            InvoiceStartMonth = e.InvoiceStartMonth,
            InvoiceStartYear = e.InvoiceStartYear,
            YearEndMonth = e.YearEndMonth,
            YearEndDay = e.YearEndDay,
            SoftClosedMonth = e.SoftClosedMonth,
            SoftClosedYear = e.SoftClosedYear,
            HardClosedMonth = e.HardClosedMonth,
            HardClosedYear = e.HardClosedYear,
            WorkOrderNo = e.WorkOrderNo,
            PaymentIntegrationTypeId = e.PaymentIntegrationTypeId,
            MerchId = e.MerchId,
            VisaFeePercentage = e.VisaFeePercentage,
            McFeePercentage = e.McFeePercentage,
            AmexFeePercentage = e.AmexFeePercentage,
            DiscoverFeePercentage = e.DiscoverFeePercentage,
            DinersFeePercentage = e.DinersFeePercentage,
            AchDebitFee = e.AchDebitFee,
            DefaultTenantIncAccountId = e.DefaultTenantIncAccountId,
            DefaultTenantExpAccountId = e.DefaultTenantExpAccountId,
            DefaultOwnerIncAccountId = e.DefaultOwnerIncAccountId,
            DefaultOwnerExpAccountId = e.DefaultOwnerExpAccountId,
            DefaultCompanyExpAccountId = e.DefaultCompanyExpAccountId,
            DefaultPmUtilityIncAccountId = e.DefaultPmUtilityIncAccountId,
            DefaultLaborIncAccountId = e.DefaultLaborIncAccountId,
            DefaultLinenTowelIncAccountId = e.DefaultLinenTowelIncAccountId,
            DefaultDepartureIncAccountId = e.DefaultDepartureIncAccountId,
            DefaultDepartureExpAccountId = e.DefaultDepartureExpAccountId,
            DefaultBankAccountId = e.DefaultBankAccountId,
            DefaultActRcvableAccountId = e.DefaultActRcvableAccountId,
            DefaultActPayableAccountId = e.DefaultActPayableAccountId,
            DefaultUndepFundsAccountId = e.DefaultUndepFundsAccountId,
            DefaultEscrowDepositAccountId = e.DefaultEscrowDepositAccountId,
            DefaultEscrowOwnersAccountId = e.DefaultEscrowOwnersAccountId,
            DefaultEscrowSecDepAccountId = e.DefaultEscrowSecDepAccountId,
            DefaultEscrowSdwAccountId = e.DefaultEscrowSdwAccountId,
            DefaultOwnActPayableAccountId = e.DefaultOwnActPayableAccountId,
            DefaultPrePayAccountId = e.DefaultPrePayAccountId,
            DefaultRetainedEarningsAccountId = e.DefaultRetainedEarningsAccountId,
            DefaultInterOfficeAccountId = e.DefaultInterOfficeAccountId,
            LogoPath = e.LogoPath,
            CheckStockPath = e.CheckStockPath,
            CheckHtml = string.IsNullOrWhiteSpace(e.CheckHtml) ? "[]" : e.CheckHtml,
            CurrentCheckNumber = e.CurrentCheckNumber,
            IsActive = e.IsActive,
            CreatedOn = e.CreatedOn,
            CreatedBy = e.CreatedBy,
            ModifiedOn = e.ModifiedOn,
            ModifiedBy = e.ModifiedBy
        };
    }
    #endregion

    #region Agents
    private Agent ConvertEntityToModel(AgentEntity e)
    {
        List<int> offices = new List<int>();
        if (!string.IsNullOrWhiteSpace(e.Offices))
        {
            try
            {
                offices = JsonSerializer.Deserialize<List<int>>(e.Offices) ?? new List<int>();
            }
            catch
            {
                offices = new List<int>();
            }
        }

        if (!offices.Any() && e.OfficeId.HasValue && e.OfficeId.Value > 0)
            offices = new List<int> { e.OfficeId.Value };

        var response = new Agent()
        {
            AgentId = e.AgentId,
            OrganizationId = e.OrganizationId,
            OfficeId = e.OfficeId,
            OfficeName = e.OfficeName,
            Offices = offices,
            AgentCode = e.AgentCode,
            Name = e.Name,
            IsActive = e.IsActive,
            CreatedOn = e.CreatedOn,
            CreatedBy = e.CreatedBy,
            ModifiedOn = e.ModifiedOn,
            ModifiedBy = e.ModifiedBy
        };

        return response;
    }
    #endregion

    #region Areas
    private Area ConvertEntityToModel(AreaEntity e)
    {
        return new Area
        {
            OrganizationId = e.OrganizationId,
            AreaId = e.AreaId,
            OfficeId = e.OfficeId,
            OfficeName = e.OfficeName,
            AreaCode = e.AreaCode,
            Name = e.Name,
            Description = e.Description,
            IsActive = e.IsActive
        };
    }
    #endregion

    #region Buildings
    private Building ConvertEntityToModel(BuildingEntity e)
    {
        return new Building
        {
            OrganizationId = e.OrganizationId,
            BuildingId = e.BuildingId,
            OfficeId = e.OfficeId,
            OfficeName = e.OfficeName,
            BuildingCode = e.BuildingCode,
            Name = e.Name,
            Description = e.Description,
            HoaName = e.HoaName,
            HoaPhone = e.HoaPhone,
            HoaEmail = e.HoaEmail,
            Heating = e.Heating,
            Ac = e.Ac,
            Elevator = e.Elevator,
            Security = e.Security,
            Gated = e.Gated,
            PetsAllowed = e.PetsAllowed,
            DogsOkay = e.DogsOkay,
            CatsOkay = e.CatsOkay,
            PoundLimit = e.PoundLimit,
            TrashPickupId = e.TrashPickupId,
            TrashRemoval = e.TrashRemoval,
            WasherDryerInBldg = e.WasherDryerInBldg,
            Deck = e.Deck,
            Patio = e.Patio,
            Yard = e.Yard,
            Garden = e.Garden,
            CommonPool = e.CommonPool,
            PrivatePool = e.PrivatePool,
            Jacuzzi = e.Jacuzzi,
            Sauna = e.Sauna,
            Gym = e.Gym,
            IsActive = e.IsActive
        };
    }
    #endregion

    #region Features
    private Feature ConvertEntityToModel(FeatureEntity e)
    {
        return new Feature
        {
            FeatureId = e.FeatureId,
            OrganizationId = e.OrganizationId,
            FeatureTypeId = (FeatureType)e.FeatureTypeId,
            FeatureCode = e.FeatureCode,
            FeatureTypeDescription = e.FeatureTypeDescription,
            HasAccess = e.HasAccess
        };
    }
    #endregion

    #region Client Requests
    private ClientRequest ConvertEntityToModel(ClientRequestEntity e)
    {
        return new ClientRequest
        {
            ClientRequestId = e.ClientRequestId,
            ClientRequestStatus = (ClientRequestStatus)e.ClientRequestStatusId,
            Name = e.Name,
            DisplayName = e.DisplayName,
            OrganizationType = (OrganizationType)e.OrganizationTypeId,
            Address1 = e.Address1,
            Address2 = e.Address2,
            Suite = e.Suite,
            City = e.City,
            State = e.State,
            Zip = e.Zip,
            IsInternational = e.IsInternational,
            Phone = e.Phone,
            Fax = e.Fax,
            ContactFirstName = e.ContactFirstName,
            ContactLastName = e.ContactLastName,
            ContactEmail = e.ContactEmail,
            ContactPhone = e.ContactPhone,
            Website = e.Website,
            LogoPath = e.LogoPath,
            PropertyCount = e.PropertyCount,
            OfficeCount = e.OfficeCount,
            OrganizationId = e.OrganizationId,
            FeatureTypes = (e.FeatureTypeIds ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(id => (FeatureType)int.Parse(id)).ToList(),
            CreatedOn = e.CreatedOn,
            ModifiedOn = e.ModifiedOn,
            ModifiedBy = e.ModifiedBy
        };
    }
    #endregion

    #region Pricing
    private Pricing ConvertEntityToModel(PricingEntity e)
    {
        return new Pricing
        {
            OrganizationId = e.OrganizationId,
            IncludedOffices = e.IncludedOffices,
            OfficePrice = e.OfficePrice,
            NegotiatedDiscount = e.NegotiatedDiscount,
            FixedMonthlyFee = e.FixedMonthlyFee
        };
    }

    private PricingFeature ConvertEntityToModel(PricingFeatureEntity e)
    {
        return new PricingFeature
        {
            FeatureTypeId = (FeatureType)e.FeatureTypeId,
            FeatureCode = e.FeatureCode,
            FeatureTypeDescription = e.FeatureTypeDescription,
            MonthlyPrice = e.MonthlyPrice
        };
    }

    private PricingMaintenanceTier ConvertEntityToModel(PricingMaintenanceTierEntity e)
    {
        return new PricingMaintenanceTier
        {
            FromProperties = e.FromProperties,
            MonthlyPrice = e.MonthlyPrice
        };
    }

    private PricingPropertyTier ConvertEntityToModel(PricingPropertyTierEntity e)
    {
        return new PricingPropertyTier
        {
            FromProperties = e.FromProperties,
            PropertyPrice = e.PropertyPrice,
            InactivePropertyPrice = e.InactivePropertyPrice
        };
    }

    private PricingOrganization ConvertEntityToModel(PricingOrganizationEntity e)
    {
        return new PricingOrganization
        {
            OrganizationId = e.OrganizationId,
            OrganizationCode = e.OrganizationCode,
            Name = e.Name,
            DisplayName = e.DisplayName,
            IsDemo = e.IsDemo,
            ActiveProperties = e.ActiveProperties,
            InactiveProperties = e.InactiveProperties,
            ActiveOffices = e.ActiveOffices
        };
    }
    #endregion

    #region ReservationStatusSettings
    private ReservationStatusSetting ConvertEntityToModel(ReservationStatusSettingEntity e)
    {
        return new ReservationStatusSetting
        {
            OrganizationId = e.OrganizationId,
            ReservationStatusId = e.ReservationStatusId,
            IsEnabled = e.IsEnabled
        };
    }
    #endregion

    #region Colors
    private Colour ConvertEntityToModel(ColorEntity e)
    {
        return new Colour
        {
            ColorId = e.ColorId,
            OrganizationId = e.OrganizationId,
            ReservationStatusId = e.ReservationStatusId,
            NoticeDays = e.NoticeDays,
            Color = e.Color,
            StatusEnabled = e.StatusEnabled
        };
    }
    #endregion

    #region Branding
    private Branding ConvertEntityToModel(BrandingEntity e)
    {
        return new Branding
        {
            OrganizationId = e.OrganizationId,
            PrimaryColor = e.PrimaryColor,
            AccentColor = e.AccentColor,
            HeaderBackgroundColor = e.HeaderBackgroundColor,
            HeaderTextColor = e.HeaderTextColor,
            LogoPath = e.LogoPath,
            CollapsedLogoPath = e.CollapsedLogoPath
        };
    }
    #endregion

    #region Regions
    private Region ConvertEntityToModel(RegionEntity e)
    {
        return new Region
        {
            OrganizationId = e.OrganizationId,
            RegionId = e.RegionId,
            OfficeId = e.OfficeId,
            OfficeName = e.OfficeName,
            RegionCode = e.RegionCode,
            Name = e.Name,
            Description = e.Description,
            IsActive = e.IsActive
        };
    }
    #endregion

    #region Terminology
    private Terminology ConvertEntityToModel(TerminologyEntity e)
    {
        return new Terminology
        {
            TermId = e.TermId,
            OrganizationId = e.OrganizationId,
            OfficeId = e.OfficeId,
            OfficeName = e.OfficeName,
            Term = e.Term,
            Replacement = e.Replacement
        };
    }
    #endregion

    #region State Forms
    private StateForm ConvertEntityToModel(StateFormEntity e)
    {
        return new StateForm
        {
            StateFormId = e.StateFormId,
            OrganizationId = e.OrganizationId,
            StateCode = e.StateCode,
            FormName = e.FormName,
            Path = e.Path,
            FormAsHtml = e.FormAsHtml
        };
    }
    #endregion

    #region Tracker Mapping
    private static TrackerContext ConvertEntityToModel(TrackerContextEntity e)
    {
        return new TrackerContext
        {
            TrackerContextId = (TrackerContextType)e.TrackerContextId,
            Code = e.Code,
            Description = e.Description,
            IsActive = e.IsActive
        };
    }

    private static TrackerDefinition ConvertEntityToModel(TrackerDefinitionEntity e)
    {
        return new TrackerDefinition
        {
            TrackerDefinitionId = e.TrackerDefinitionId,
            OrganizationId = e.OrganizationId,
            OfficeId = e.OfficeId,
            OfficeName = e.OfficeName,
            TrackerContextId = (TrackerContextType)e.TrackerContextId,
            TrackerContextCode = e.TrackerContextCode,
            DisplayName = e.DisplayName,
            Description = e.Description,
            SortOrder = e.SortOrder,
            IsActive = e.IsActive,
            CreatedOn = e.CreatedOn,
            CreatedBy = e.CreatedBy,
            ModifiedOn = e.ModifiedOn,
            ModifiedBy = e.ModifiedBy
        };
    }

    private static TrackerDefinitionOption ConvertEntityToModel(TrackerDefinitionOptionEntity e)
    {
        return new TrackerDefinitionOption
        {
            TrackerDefinitionOptionId = e.TrackerDefinitionOptionId,
            TrackerDefinitionId = e.TrackerDefinitionId,
            OrganizationId = e.OrganizationId,
            OfficeId = e.OfficeId,
            OfficeName = e.OfficeName,
            TrackerContextId = (TrackerContextType)e.TrackerContextId,
            TrackerContextCode = e.TrackerContextCode,
            TrackerDisplayName = e.TrackerDisplayName,
            TrackerDescription = e.TrackerDescription,
            TrackerSortOrder = e.TrackerSortOrder,
            Label = e.Label,
            OptionDescription = e.OptionDescription,
            OptionSortOrder = e.OptionSortOrder,
            IsActive = e.IsActive
        };
    }
    #endregion
}
