using Microsoft.Data.SqlClient;
using RentAll.Domain.Models;
using RentAll.Infrastructure.Configuration;

namespace RentAll.Infrastructure.Repositories.Organizations;

public partial class OrganizationRepository
{
    #region Selects
    public async Task<IEnumerable<Office>> GetOfficesByOrganizationIdAsync(Guid organizationId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<OfficeEntity>("Organization.Office_GetAll", new
        {
            OrganizationId = organizationId
        });

        if (res == null || !res.Any())
            return Enumerable.Empty<Office>();

        return res.Select(ConvertEntityToModel);
    }
    public async Task<IEnumerable<Office>> GetOfficesByOfficeIdsAsync(Guid organizationId, string officeAccess)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<OfficeEntity>("Organization.Office_GetAllByOfficeIds", new
        {
            OrganizationId = organizationId,
            Offices = officeAccess
        });

        if (res == null || !res.Any())
            return Enumerable.Empty<Office>();

        return res.Select(ConvertEntityToModel);
    }

    public async Task<Office?> GetOfficeByIdAsync(int officeId, Guid organizationId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<OfficeEntity>("Organization.Office_GetById", new
        {
            OfficeId = officeId,
            OrganizationId = organizationId
        });

        if (res == null || !res.Any())
            return null;

        return ConvertEntityToModel(res.FirstOrDefault()!);
    }

    public async Task<Office?> GetOfficeByOfficeCodeAsync(string officeCode, Guid organizationId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<OfficeEntity>("Organization.Office_GetByCode", new
        {
            OfficeCode = officeCode,
            OrganizationId = organizationId
        });

        if (res == null || !res.Any())
            return null;

        return ConvertEntityToModel(res.FirstOrDefault()!);
    }

    public async Task<bool> ExistsByOfficeCodeAsync(string officeCode, Guid organizationId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var result = await db.DapperProcQueryScalarAsync<int>("Organization.Office_ExistsByCode", new
        {
            OfficeCode = officeCode,
            OrganizationId = organizationId
        });

        return result == 1;
    }
    #endregion

    #region Creates
    public async Task<Office> CreateAsync(Office office)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<OfficeEntity>("Organization.Office_Add", new
        {
            OrganizationId = office.OrganizationId,
            OfficeCode = office.OfficeCode,
            Name = office.Name,
            Address1 = office.Address1,
            Address2 = office.Address2,
            Suite = office.Suite,
            City = office.City,
            State = office.State,
            Zip = office.Zip,
            Phone = office.Phone,
            Fax = office.Fax,
            Website = office.Website,
            PropertyLink = office.PropertyLink,
            LogoPath = office.LogoPath,
            MaintenanceEmail = office.MaintenanceEmail,
            AfterHoursPhone = office.AfterHoursPhone,
            AfterHoursInstructions = office.AfterHoursInstructions,
            IrsMethodTypeId = (int)office.IrsMethodType,
            UseDailyOnResBoard = office.UseDailyOnResBoard,
            UseStrictOnTickets = office.UseStrictOnTickets,
            UseExternalRefNo = office.UseExternalRefNo,
            PetFeeTimesNoDogs = office.PetFeeTimesNoDogs,
            SortPropertiesNumerically = office.SortPropertiesNumerically,
            ExcludeInvoiceFromSubject = office.ExcludeInvoiceFromSubject,
            DaysToRefundDeposit = office.DaysToRefundDeposit,
            DefaultDeposit = office.DefaultDeposit,
            DefaultSdw = office.DefaultSdw,
            DefaultKeyFee = office.DefaultKeyFee,
            UndisclosedPetFee = office.UndisclosedPetFee,
            MinimumSmokingFee = office.MinimumSmokingFee,
            UtilityOneBed = office.UtilityOneBed,
            UtilityTwoBed = office.UtilityTwoBed,
            UtilityThreeBed = office.UtilityThreeBed,
            UtilityFourBed = office.UtilityFourBed,
            UtilityHouse = office.UtilityHouse,
            MaidOneBed = office.MaidOneBed,
            MaidTwoBed = office.MaidTwoBed,
            MaidThreeBed = office.MaidThreeBed,
            MaidFourBed = office.MaidFourBed,
            MaidHouse = office.MaidHouse,
            ParkingLowEnd = office.ParkingLowEnd,
            ParkingHighEnd = office.ParkingHighEnd,
            DefaultMarkup = office.DefaultMarkup,
            DefaultRevenueSplitOwner = office.DefaultRevenueSplitOwner,
            DefaultRevenueSplitOffice = office.DefaultRevenueSplitOffice,
            DefaultWorkingCapitalBalance = office.DefaultWorkingCapitalBalance,
            DefaultHourlyLaborCost = office.DefaultHourlyLaborCost,
            DefaultLinenTowelOneBed = office.DefaultLinenTowelOneBed,
            DefaultLinenTowelTwoBed = office.DefaultLinenTowelTwoBed,
            DefaultLinenTowelThreeBed = office.DefaultLinenTowelThreeBed,
            DefaultLinenTowelFourBed = office.DefaultLinenTowelFourBed,
            DefaultOnlineFee = office.DefaultOnlineFee,
            DefaultOnlineClean = office.DefaultOnlineClean,
            DefaultOfflineFee = office.DefaultOfflineFee,
            FurnishedRentChargeCcId = office.FurnishedRentChargeCcId,
            FurnishedRentExpenseCcId = office.FurnishedRentExpenseCcId,
            UnfurnishedRentChargeCcId = office.UnfurnishedRentChargeCcId,
            UnfurnishedRentExpenseCcId = office.UnfurnishedRentExpenseCcId,
            MaidServiceChargeCcId = office.MaidServiceChargeCcId,
            MaidServiceExpenseCcId = office.MaidServiceExpenseCcId,
            ParkingChargeCcId = office.ParkingChargeCcId,
            ParkingExpenseCcId = office.ParkingExpenseCcId,
            DepartureFeeCcId = office.DepartureFeeCcId,
            PetFeeCcId = office.PetFeeCcId,
            ApplicationFeeCcId = office.ApplicationFeeCcId,
            AdministrativeFeeCcId = office.AdministrativeFeeCcId,
            SecurityDepositCcId = office.SecurityDepositCcId,
            SecurityDepositWaiverCcId = office.SecurityDepositWaiverCcId,
            CreditCardSurchargeCcId = office.CreditCardSurchargeCcId,
            QuotePreface = office.QuotePreface,
            QuoteSuffix = office.QuoteSuffix,
            QuoteDisclaimer = office.QuoteDisclaimer,
            QuotePropertyCode = office.QuotePropertyCode,
            QuotePetFee = office.QuotePetFee,
            QuoteDepartureFee = office.QuoteDepartureFee,
            QuoteMaidFee = office.QuoteMaidFee,
            DocuSignApiAccountId = office.DocuSignApiAccountId,
            DocuSignBaseUri = office.DocuSignBaseUri,
            QbNameTypeId = office.QbNameType.HasValue ? (int?)office.QbNameType.Value : null,
            QbClassTypeId = office.QbClassType.HasValue ? (int?)office.QbClassType.Value : null,
            EmailListForReservations = office.EmailListForReservations,
            IsInternational = office.IsInternational,
            IsActive = office.IsActive
        });

        if (res == null || !res.Any())
            throw new Exception("Office not created");

        return ConvertEntityToModel(res.FirstOrDefault()!);
    }
    #endregion

    #region Updates
    public async Task<Office> UpdateByIdAsync(Office office)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<OfficeEntity>("Organization.Office_UpdateById", new
        {
            OfficeId = office.OfficeId,
            OrganizationId = office.OrganizationId,
            OfficeCode = office.OfficeCode,
            Name = office.Name,
            Address1 = office.Address1,
            Address2 = office.Address2,
            Suite = office.Suite,
            City = office.City,
            State = office.State,
            Zip = office.Zip,
            Phone = office.Phone,
            Fax = office.Fax,
            Website = office.Website,
            PropertyLink = office.PropertyLink,
            LogoPath = office.LogoPath,
            MaintenanceEmail = office.MaintenanceEmail,
            AfterHoursPhone = office.AfterHoursPhone,
            AfterHoursInstructions = office.AfterHoursInstructions,
            IrsMethodTypeId = (int)office.IrsMethodType,
            UseDailyOnResBoard = office.UseDailyOnResBoard,
            UseStrictOnTickets = office.UseStrictOnTickets,
            UseExternalRefNo = office.UseExternalRefNo,
            PetFeeTimesNoDogs = office.PetFeeTimesNoDogs,
            SortPropertiesNumerically = office.SortPropertiesNumerically,
            ExcludeInvoiceFromSubject = office.ExcludeInvoiceFromSubject,
            DaysToRefundDeposit = office.DaysToRefundDeposit,
            DefaultDeposit = office.DefaultDeposit,
            DefaultSdw = office.DefaultSdw,
            DefaultKeyFee = office.DefaultKeyFee,
            UndisclosedPetFee = office.UndisclosedPetFee,
            MinimumSmokingFee = office.MinimumSmokingFee,
            UtilityOneBed = office.UtilityOneBed,
            UtilityTwoBed = office.UtilityTwoBed,
            UtilityThreeBed = office.UtilityThreeBed,
            UtilityFourBed = office.UtilityFourBed,
            UtilityHouse = office.UtilityHouse,
            MaidOneBed = office.MaidOneBed,
            MaidTwoBed = office.MaidTwoBed,
            MaidThreeBed = office.MaidThreeBed,
            MaidFourBed = office.MaidFourBed,
            MaidHouse = office.MaidHouse,
            ParkingLowEnd = office.ParkingLowEnd,
            ParkingHighEnd = office.ParkingHighEnd,
            DefaultMarkup = office.DefaultMarkup,
            DefaultRevenueSplitOwner = office.DefaultRevenueSplitOwner,
            DefaultRevenueSplitOffice = office.DefaultRevenueSplitOffice,
            DefaultWorkingCapitalBalance = office.DefaultWorkingCapitalBalance,
            DefaultHourlyLaborCost = office.DefaultHourlyLaborCost,
            DefaultLinenTowelOneBed = office.DefaultLinenTowelOneBed,
            DefaultLinenTowelTwoBed = office.DefaultLinenTowelTwoBed,
            DefaultLinenTowelThreeBed = office.DefaultLinenTowelThreeBed,
            DefaultLinenTowelFourBed = office.DefaultLinenTowelFourBed,
            DefaultOnlineFee = office.DefaultOnlineFee,
            DefaultOnlineClean = office.DefaultOnlineClean,
            DefaultOfflineFee = office.DefaultOfflineFee,
            FurnishedRentChargeCcId = office.FurnishedRentChargeCcId,
            FurnishedRentExpenseCcId = office.FurnishedRentExpenseCcId,
            UnfurnishedRentChargeCcId = office.UnfurnishedRentChargeCcId,
            UnfurnishedRentExpenseCcId = office.UnfurnishedRentExpenseCcId,
            MaidServiceChargeCcId = office.MaidServiceChargeCcId,
            MaidServiceExpenseCcId = office.MaidServiceExpenseCcId,
            ParkingChargeCcId = office.ParkingChargeCcId,
            ParkingExpenseCcId = office.ParkingExpenseCcId,
            DepartureFeeCcId = office.DepartureFeeCcId,
            PetFeeCcId = office.PetFeeCcId,
            ApplicationFeeCcId = office.ApplicationFeeCcId,
            AdministrativeFeeCcId = office.AdministrativeFeeCcId,
            SecurityDepositCcId = office.SecurityDepositCcId,
            SecurityDepositWaiverCcId = office.SecurityDepositWaiverCcId,
            CreditCardSurchargeCcId = office.CreditCardSurchargeCcId,
            QuotePreface = office.QuotePreface,
            QuoteSuffix = office.QuoteSuffix,
            QuoteDisclaimer = office.QuoteDisclaimer,
            QuotePropertyCode = office.QuotePropertyCode,
            QuotePetFee = office.QuotePetFee,
            QuoteDepartureFee = office.QuoteDepartureFee,
            QuoteMaidFee = office.QuoteMaidFee,
            DocuSignApiAccountId = office.DocuSignApiAccountId,
            DocuSignBaseUri = office.DocuSignBaseUri,
            QbNameTypeId = office.QbNameType.HasValue ? (int?)office.QbNameType.Value : null,
            QbClassTypeId = office.QbClassType.HasValue ? (int?)office.QbClassType.Value : null,
            EmailListForReservations = office.EmailListForReservations,
            IsInternational = office.IsInternational,
            IsActive = office.IsActive
        });

        if (res == null || !res.Any())
            throw new Exception("Office not found");

        return ConvertEntityToModel(res.FirstOrDefault()!);
    }
    #endregion

    #region Deletes
    public async Task DeleteOfficeByIdAsync(int officeId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        await db.DapperProcExecuteAsync("Organization.Office_DeleteById", new
        {
            OfficeId = officeId
        });
    }
    #endregion
}
