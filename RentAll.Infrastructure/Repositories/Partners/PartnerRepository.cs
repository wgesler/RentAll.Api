using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using RentAll.Domain.Configuration;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Partners;
using RentAll.Domain.Models.Properties;
using RentAll.Infrastructure.Configuration;
using RentAll.Infrastructure.Entities.Partners;
using RentAll.Infrastructure.Repositories.Properties;

namespace RentAll.Infrastructure.Repositories.Partners;

public class PartnerRepository : IPartnerRepository
{
    private readonly string _dbConnectionString;

    public PartnerRepository(IOptions<AppSettings> appSettings)
    {
        _dbConnectionString = appSettings.Value.DbConnections.Find(o => o.DbName.Equals("rentall", StringComparison.CurrentCultureIgnoreCase))!.ConnectionString;
    }

    public async Task<IEnumerable<PropertyList>> GetAllPropertiesAsync(Guid userId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var (headers, rows) = await db.DapperProcQueryMultipleAsync<PropertyListEntity, PropertyICalEntity>("Partner.Partner_GetAllProperties", new
        {
            UserId = userId
        });

        return (headers ?? []).Select(header =>
        {
            var property = ConvertEntityToModel(header);
            property.ExternalCalendars = PropertyRepository.MapICalUrls(header.PropertyId, rows);
            return property;
        }).ToList();
    }

    public async Task<IEnumerable<ExternalExportPropertyList>> GetExternalExportListAsync()
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var (headers, rows) = await db.DapperProcQueryMultipleAsync<ExternalExportPropertyListEntity, PropertyICalEntity>("Partner.Partner_GetExternalExportList");

        return (headers ?? []).Select(header =>
        {
            var property = ConvertExternalExportEntityToModel(header);
            property.ExternalCalendars = PropertyRepository.MapICalUrls(header.PropertyId, rows);
            return property;
        }).ToList();
    }

    public async Task<IEnumerable<PropertyList>> GetActivePropertyListBySelectionCriteriaAsync(Guid userId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var (headers, rows) = await db.DapperProcQueryMultipleAsync<PropertyListEntity, PropertyICalEntity>("Partner.Partner_GetActiveListBySelection", new
        {
            UserId = userId
        });

        return (headers ?? []).Select(header =>
        {
            var property = ConvertEntityToModel(header);
            property.ExternalCalendars = PropertyRepository.MapICalUrls(header.PropertyId, rows);
            return property;
        }).ToList();
    }

    public async Task<IEnumerable<ReservationList>> GetReservationListByUserIdAsync(Guid userId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<ReservationListEntity>("Partner.Partner_GetReservationList", new
        {
            UserId = userId
        });

        if (res == null || !res.Any())
            return Enumerable.Empty<ReservationList>();

        return res.Select(ConvertReservationListEntityToModel);
    }

    public async Task<IEnumerable<PartnerCityState>> GetListOfCitiesAsync()
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<PartnerCityStateEntity>("Partner.Partner_GetListOfCities");

        if (res == null || !res.Any())
            return Enumerable.Empty<PartnerCityState>();

        return res.Select(e => new PartnerCityState
        {
            City = e.City,
            State = e.State
        });
    }

    public async Task<PartnerContact?> GetPartnerContactAsync(Guid propertyId, Guid userId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<PartnerContactEntity>("Partner.Partner_GetPartnerContact", new
        {
            PropertyId = propertyId,
            UserId = userId
        });

        var contact = res?.FirstOrDefault();
        if (contact == null)
            return null;

        return new PartnerContact
        {
            CompanyName = contact.CompanyName,
            Name = contact.Name,
            Phone = contact.Phone,
            Email = contact.Email
        };
    }

    private static ReservationList ConvertReservationListEntityToModel(ReservationListEntity e) =>
        new()
        {
            ReservationId = e.ReservationId,
            ReservationCode = e.ReservationCode,
            PropertyId = e.PropertyId,
            PropertyCode = e.PropertyCode,
            NoticeStatusId = e.NoticeStatusId,
            OfficeId = e.OfficeId,
            OfficeName = e.OfficeName,
            ContactId = e.ContactId,
            ContactName = e.ContactName,
            CompanyId = e.CompanyId,
            TenantName = e.TenantName,
            CompanyName = e.CompanyName,
            AgentCode = e.AgentCode,
            MonthlyRate = e.MonthlyRate,
            DailyRate = e.DailyRate,
            BillingRate = e.BillingRate,
            BillingTypeId = e.BillingTypeId,
            BillingMethodId = e.BillingMethodId,
            ArrivalDate = e.ArrivalDate,
            DepartureDate = e.DepartureDate,
            ReservationType = (ReservationType)e.ReservationTypeId,
            ReservationStatus = (ReservationStatus)e.ReservationStatusId,
            ReservationNotice = (ReservationNotice)e.ReservationNoticeId,
            CurrentInvoiceNo = e.CurrentInvoiceNo,
            HasPets = e.HasPets,
            MaidUserId = e.MaidUserId,
            MaidStartDate = e.MaidStartDate,
            Frequency = (FrequencyType)e.FrequencyId,
            MaidServiceFee = e.MaidServiceFee,
            IsActive = e.IsActive,
            CreatedOn = e.CreatedOn,
            aCleanerUserId = e.aCleanerUserId,
            aCleaningDate = e.aCleaningDate,
            aCarpetUserId = e.aCarpetUserId,
            aCarpetDate = e.aCarpetDate,
            aInspectorUserId = e.aInspectorUserId,
            aInspectingDate = e.aInspectingDate,
            dCleanerUserId = e.dCleanerUserId,
            dCleaningDate = e.dCleaningDate,
            dCarpetUserId = e.dCarpetUserId,
            dCarpetDate = e.dCarpetDate,
            dInspectorUserId = e.dInspectorUserId,
            dInspectingDate = e.dInspectingDate
        };

    private static ExternalExportPropertyList ConvertExternalExportEntityToModel(ExternalExportPropertyListEntity e) =>
        new()
        {
            PropertyId = e.PropertyId,
            OrganizationId = e.OrganizationId,
            PropertyCode = e.PropertyCode,
            ExternalRefNo = e.ExternalRefNo,
            PropertyLeaseTypeId = e.PropertyLeaseTypeId,
            Address1 = e.Address1,
            Suite = e.Suite,
            City = e.City,
            State = e.State,
            Zip = e.Zip,
            OfficeId = e.OfficeId,
            OfficeName = e.OfficeName,
            VendorId = e.VendorId,
            AvailableFrom = e.AvailableFrom,
            AvailableUntil = e.AvailableUntil,
            UnitLevel = e.UnitLevel,
            Bedrooms = e.Bedrooms,
            Bathrooms = e.Bathrooms,
            Accommodates = e.Accommodates,
            SquareFeet = e.SquareFeet,
            PropertyTypeId = e.PropertyTypeId,
            PropertyStyleId = e.PropertyStyleId,
            Unfurnished = e.Unfurnished,
            MonthlyRate = e.MonthlyRate,
            DailyRate = e.DailyRate,
            DepartureFee = e.DepartureFee,
            PetFee = e.PetFee,
            MonthlyUtilityAllowance = e.MonthlyUtilityAllowance,
            MaidServiceFee = e.MaidServiceFee,
            PropertyStatusId = e.PropertyStatusId,
            Latitude = e.Latitude,
            Longitude = e.Longitude,
            ExternalCalendars = [],
            Description = e.Description
        };

    private static PropertyList ConvertEntityToModel(PropertyListEntity e) =>
        new()
        {
            PropertyId = e.PropertyId,
            PropertyCode = e.PropertyCode,
            PropertyLeaseType = (PropertyLeaseType)e.PropertyLeaseTypeId,
            AgentId = e.AgentId,
            ShortAddress = e.ShortAddress,
            OfficeId = e.OfficeId,
            OfficeName = e.OfficeName,
            Owner1Id = e.Owner1Id,
            VendorId = e.VendorId,
            ContactName = e.ContactName,
            AvailableFrom = e.AvailableFrom,
            AvailableUntil = e.AvailableUntil,
            UnitLevel = e.UnitLevel,
            Bedrooms = e.Bedrooms,
            Bathrooms = e.Bathrooms,
            Accommodates = e.Accommodates,
            SquareFeet = e.SquareFeet,
            PropertyType = (PropertyType)e.PropertyTypeId,
            Unfurnished = e.Unfurnished,
            MonthlyRate = e.MonthlyRate,
            DailyRate = e.DailyRate,
            DepartureFee = e.DepartureFee,
            PetFee = e.PetFee,
            MonthlyUtilityAllowance = e.MonthlyUtilityAllowance,
            MaidServiceFee = e.MaidServiceFee,
            PropertyStatus = (PropertyStatus)e.PropertyStatusId,
            NoticeStatus = (NoticeStatusType)e.NoticeStatusId,
            BedroomId1 = e.BedroomId1,
            BedroomId2 = e.BedroomId2,
            BedroomId3 = e.BedroomId3,
            BedroomId4 = e.BedroomId4,
            onCleanerUserId = e.onCleanerUserId,
            onCleaningDate = e.onCleaningDate,
            onCarpetUserId = e.onCarpetUserId,
            onCarpetDate = e.onCarpetDate,
            onInspectorUserId = e.onInspectorUserId,
            onInspectingDate = e.onInspectingDate,
            offCleanerUserId = e.offCleanerUserId,
            offCleaningDate = e.offCleaningDate,
            offCarpetUserId = e.offCarpetUserId,
            offCarpetDate = e.offCarpetDate,
            offInspectorUserId = e.offInspectorUserId,
            offInspectingDate = e.offInspectingDate,
            OnlineChecked = e.OnlineChecked,
            OfflineChecked = e.OfflineChecked,
            ExternalCalendars = [],
            IsActive = e.IsActive
        };
}
