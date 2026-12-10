using Microsoft.Extensions.Options;
using RentAll.Domain.Configuration;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Properties;
using RentAll.Infrastructure.Serialization;
using System.Text.Json;

namespace RentAll.Infrastructure.Repositories.Properties
{
    public partial class PropertyRepository : IPropertyRepository
    {
        private static readonly JsonSerializerOptions JsonOptions = SqlColumnJsonSerializerOptions.CaseInsensitive;

        private readonly string _dbConnectionString;

        public PropertyRepository(IOptions<AppSettings> appSettings)
        {
            _dbConnectionString = appSettings.Value.DbConnections.Find(o => o.DbName.Equals("rentall", StringComparison.CurrentCultureIgnoreCase))!.ConnectionString;
        }

        private Property ConvertEntityToModel(PropertyEntity e)
        {
            var response = new Property()
            {
                PropertyId = e.PropertyId,
                OrganizationId = e.OrganizationId,
                PropertyCode = e.PropertyCode,
                ExternalRefNo = e.ExternalRefNo,
                PropertyLeaseType = (PropertyLeaseType)e.PropertyLeaseTypeId,
                AgentId = e.AgentId,
                Owner1Id = e.Owner1Id,
                Owner2Id = e.Owner2Id,
                Owner3Id = e.Owner3Id,
                VendorId = e.VendorId,
                AvailableFrom = e.AvailableFrom,
                AvailableUntil = e.AvailableUntil,
                ConfirmationNo = e.ConfirmationNo,
                MinStay = e.MinStay,
                MaxStay = e.MaxStay,
                CheckInTime = (CheckInTime)e.CheckInTimeId,
                CheckOutTime = (CheckOutTime)e.CheckOutTimeId,
                PropertyStyle = (PropertyStyle)e.PropertyStyleId,
                PropertyType = (PropertyType)e.PropertyTypeId,
                PropertyStatus = (PropertyStatus)e.PropertyStatusId,
                NoticeToVacate = (ReservationNotice)e.NoticeToVacateId,
                NoticeStatus = (NoticeStatusType)e.NoticeStatusId,
                OfficeId = e.OfficeId,
                OfficeName = e.OfficeName,
                BuildingId = e.BuildingId,
                RegionId = e.RegionId,
                AreaId = e.AreaId,
                Latitude = e.Latitude,
                Longitude = e.Longitude,
                ExternalCalendars = [],
                MonthlyRate = e.MonthlyRate,
                DailyRate = e.DailyRate,
                DepartureFee = e.DepartureFee,
                MaidServiceFee = e.MaidServiceFee,
                PetFee = e.PetFee,
                MonthlyUtilityAllowance = e.MonthlyUtilityAllowance,
                BldgNo = e.BldgNo,
                UnitLevel = e.UnitLevel,
                Bedrooms = e.Bedrooms,
                Bathrooms = e.Bathrooms,
                Accommodates = e.Accommodates,
                SquareFeet = e.SquareFeet,
                BedroomId1 = e.BedroomId1,
                BedroomId2 = e.BedroomId2,
                BedroomId3 = e.BedroomId3,
                BedroomId4 = e.BedroomId4,
                Sofabed = e.Sofabed,
                Address1 = e.Address1,
                Address2 = e.Address2,
                Suite = e.Suite,
                City = e.City,
                State = e.State,
                Zip = e.Zip,
                IsInternational = e.IsInternational,
                Phone = e.Phone,
                CommunityAddress = e.CommunityAddress,
                Neighborhood = e.Neighborhood,
                CrossStreet = e.CrossStreet,
                View = e.View,
                Mailbox = e.Mailbox,
                Unfurnished = e.Unfurnished,
                Heating = e.Heating,
                Ac = e.Ac,
                Elevator = e.Elevator,
                Security = e.Security,
                Gated = e.Gated,
                PetsAllowed = e.PetsAllowed,
                DogsOkay = e.DogsOkay,
                CatsOkay = e.CatsOkay,
                PoundLimit = e.PoundLimit,
                Smoking = e.Smoking,
                Parking = e.Parking,
                ParkingNotes = e.ParkingNotes,
                AlarmCode = e.AlarmCode,
                UnitMstrCode = e.UnitMstrCode,
                BldgMstrCode = e.BldgMstrCode,
                BldgTenantCode = e.BldgTenantCode,
                MailRoomCode = e.MailRoomCode,
                GateCode = e.GateCode,
                TrashCode = e.TrashCode,
                StorageCode = e.StorageCode,
                Kitchen = e.Kitchen,
                Oven = e.Oven,
                Refrigerator = e.Refrigerator,
                Microwave = e.Microwave,
                Dishwasher = e.Dishwasher,
                Bathtub = e.Bathtub,
                WasherDryerInUnit = e.WasherDryerInUnit,
                WasherDryerInBldg = e.WasherDryerInBldg,
                Tv = e.Tv,
                Cable = e.Cable,
                Dvd = e.Dvd,
                Streaming = e.Streaming,
                FastInternet = e.FastInternet,
                InternetNetwork = e.InternetNetwork,
                InternetPassword = e.InternetPassword,
                Deck = e.Deck,
                Patio = e.Patio,
                Yard = e.Yard,
                Garden = e.Garden,
                CommonPool = e.CommonPool,
                PrivatePool = e.PrivatePool,
                Jacuzzi = e.Jacuzzi,
                Sauna = e.Sauna,
                Gym = e.Gym,
                TrashPickupId = e.TrashPickupId,
                TrashRemoval = e.TrashRemoval,
                Amenities = e.Amenities,
                Description = e.Description,
                Notes = e.Notes,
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
                CurrentReservationId = e.CurrentReservationId,
                IsActive = e.IsActive,
                IsDeleted = e.IsDeleted,
                CreatedOn = e.CreatedOn,
                CreatedBy = e.CreatedBy,
                ModifiedOn = e.ModifiedOn,
                ModifiedBy = e.ModifiedBy
            };

            return response;
        }

        private PropertyList ConvertEntityToModel(PropertyListEntity e)
        {
            return new PropertyList
            {
                PropertyId = e.PropertyId,
                PropertyCode = e.PropertyCode,
                ExternalRefNo = e.ExternalRefNo,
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

        private static PropertyAgreement ConvertEntityToModel(PropertyAgreementEntity e) => new()
        {
            AgreementLines = DeserializeAgreementLines(e.AgreementLines),
            PropertyId = e.PropertyId,
            OrganizationId = e.OrganizationId,
            OfficeId = e.OfficeId,
            ManagementFeeType = (ManagementFeeType)e.ManagementFeeTypeId,
            FlatRateAmount = e.FlatRateAmount,
            W9Path = e.W9Path,
            InsurancePath = e.InsurancePath,
            InsuranceExpiration = e.InsuranceExpiration,
            AgreementPath = e.AgreementPath,
            Markup = e.Markup,
            RevenueSplitOwner = e.RevenueSplitOwner ?? 0m,
            RevenueSplitOffice = e.RevenueSplitOffice ?? 0m,
            WorkingCapitalBalance = e.WorkingCapitalBalance,
            LinenAndTowelFee = e.LinenAndTowelFee,
            IsMonthly = e.IsMonthly,
            HourlyLaborCost = e.HourlyLaborCost,
            BankName = e.BankName,
            RoutingNumber = e.RoutingNumber,
            AccountNumber = e.AccountNumber,
            AccountNumberLastFour = e.AccountNumberLastFour,
            OwnerPaymentType = (OwnerPaymentType)e.OwnerPaymentTypeId,
            Notes = e.Notes
        };

        private static List<AgreementLine> DeserializeAgreementLines(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new List<AgreementLine>();

            try
            {
                var entityLines = JsonSerializer.Deserialize<List<AgreementLineEntity>>(json, JsonOptions) ?? new List<AgreementLineEntity>();
                return entityLines.Select(ConvertAgreementLineEntityToModel).ToList();
            }
            catch
            {
                return new List<AgreementLine>();
            }
        }

        private static AgreementLine ConvertAgreementLineEntityToModel(AgreementLineEntity e)
        {
            return new AgreementLine
            {
                AgreementLineId = e.AgreementLineId,
                AgreementId = e.AgreementId,
                OrganizationId = e.OrganizationId,
                OfficeId = e.OfficeId,
                Title = e.Title,
                VendorId = e.VendorId,
                VendorName = e.VendorName,
                TermsId = e.TermsId,
                Terms = e.Terms,
                StartDate = e.StartDate,
                EndDate = e.EndDate,
                Deposit = e.Deposit,
                OneTime = e.OneTime,
                Monthly = e.Monthly,
                Daily = e.Daily,
                CurrencyId = e.CurrencyId,
                ChartOfAccountId = e.ChartOfAccountId,
                IsRent = e.IsRent,
                ReceiptTypeId = e.ReceiptTypeId,
                Notes = e.Notes
            };
        }

        private static PropertyPhoto ConvertEntityToModel(PropertyPhotoEntity e) => new()
        {
            PhotoId = e.PhotoId,
            PropertyId = e.PropertyId,
            Order = e.Order,
            PhotoPath = e.PhotoPath
        };

        private static PropertyPhotoImport ConvertEntityToModel(PropertyPhotoImportEntity e) => new()
        {
            ImportId = e.ImportId,
            OrganizationId = e.OrganizationId,
            OfficeId = e.OfficeId,
            VendorId = e.VendorId,
            PropertyId = e.PropertyId,
            PropertyCode = e.PropertyCode,
            Status = (PropertyPhotoImportStatus)e.Status,
            CreatedOn = e.CreatedOn,
            CompletedOn = e.CompletedOn
        };

        private static PropertyPhotoImportItem ConvertEntityToModel(PropertyPhotoImportItemEntity e) => new()
        {
            ImportItemId = e.ImportItemId,
            ImportId = e.ImportId,
            ItemIndex = e.ItemIndex,
            Url = e.Url,
            SortOrder = e.SortOrder,
            Status = (PropertyPhotoImportItemStatus)e.Status,
            ErrorMessage = e.ErrorMessage,
            PhotoId = e.PhotoId,
            StartedOn = e.StartedOn,
            CompletedOn = e.CompletedOn,
            AttemptCount = e.AttemptCount
        };

        private static PropertyListingShare ConvertEntityToModel(PropertyListingShareEntity e) => new()
        {
            ShareId = e.ShareId,
            PropertyId = e.PropertyId,
            OrganizationId = e.OrganizationId,
            TokenHash = e.TokenHash,
            ExpiresOn = e.ExpiresOn
        };

        private PropertyHtml ConvertEntityToModel(PropertyHtmlEntity e)
        {
            var response = new PropertyHtml()
            {
                PropertyId = e.PropertyId,
                OrganizationId = e.OrganizationId,
                WelcomeLetter = e.WelcomeLetter,
                DepartureLetter = e.DepartureLetter ?? string.Empty,
                Lease = e.Lease,
                Invoice = e.Invoice,
                WorkOrder = e.WorkOrder,
                OwnerStatement = e.OwnerStatement ?? string.Empty,
                SecurityDepositReport = e.SecurityDepositReport ?? string.Empty,
                LetterOfResponsibility = e.LetterOfResponsibility,
                NoticeToVacate = e.NoticeToVacate,
                CreditAuthorization = e.CreditAuthorization,
                CreditApplicationBusiness = e.CreditApplicationBusiness,
                CreditApplicationIndividual = e.CreditApplicationIndividual,
                IsDeleted = e.IsDeleted,
                CreatedOn = e.CreatedOn,
                CreatedBy = e.CreatedBy,
                ModifiedOn = e.ModifiedOn,
                ModifiedBy = e.ModifiedBy
            };

            return response;
        }

        private PropertyInformation ConvertEntityToModel(PropertyInformationEntity e)
        {
            var response = new PropertyInformation()
            {
                PropertyId = e.PropertyId,
                OrganizationId = e.OrganizationId,
                ArrivalInstructions = e.ArrivalInstructions,
                MailboxInstructions = e.MailboxInstructions,
                PackageInstructions = e.PackageInstructions,
                ParkingInformation = e.ParkingInformation,
                Access = e.Access,
                Laundry = e.Laundry,
                ProvidedFurnishings = e.ProvidedFurnishings,
                Housekeeping = e.Housekeeping,
                TelevisionSource = e.TelevisionSource,
                InternetService = e.InternetService,
                KeyReturn = e.KeyReturn,
                DepartureInstructions = e.DepartureInstructions,
                DepartureCleaning = e.DepartureCleaning,
                DepartureMail = e.DepartureMail,
                DepartureFees = e.DepartureFees,
                Concierge = e.Concierge,
                MaintenanceEmail = e.MaintenanceEmail,
                EmergencyPhone = e.EmergencyPhone,
                AdditionalNotes = e.AdditionalNotes,
                CreatedOn = e.CreatedOn,
                CreatedBy = e.CreatedBy,
                ModifiedOn = e.ModifiedOn,
                ModifiedBy = e.ModifiedBy
            };

            return response;
        }

        private static PropertySelection ConvertEntityToModel(PropertySelectionEntity e)
        {
            var buildingCodes = new List<string>();
            if (!string.IsNullOrWhiteSpace(e.BuildingCodes))
            {
                try
                {
                    buildingCodes = JsonSerializer.Deserialize<List<string>>(e.BuildingCodes) ?? new List<string>();
                }
                catch
                {
                    buildingCodes = new List<string>();
                }
            }

            var regionCodes = new List<string>();
            if (!string.IsNullOrWhiteSpace(e.RegionCodes))
            {
                try
                {
                    regionCodes = JsonSerializer.Deserialize<List<string>>(e.RegionCodes) ?? new List<string>();
                }
                catch
                {
                    regionCodes = new List<string>();
                }
            }

            var areaCodes = new List<string>();
            if (!string.IsNullOrWhiteSpace(e.AreaCodes))
            {
                try
                {
                    areaCodes = JsonSerializer.Deserialize<List<string>>(e.AreaCodes) ?? new List<string>();
                }
                catch
                {
                    areaCodes = new List<string>();
                }
            }

            return new PropertySelection
            {
                UserId = e.UserId,
                FromUnitLevel = e.FromUnitLevel,
                ToUnitLevel = e.ToUnitLevel,
                FromBeds = e.FromBeds,
                ToBeds = e.ToBeds,
                Accommodates = e.Accommodates,
                MaxRent = e.MaxRent,
                PropertyCode = e.PropertyCode,
                PropertyLeaseTypeId = e.PropertyLeaseTypeId,
                PropertyTypeId = e.PropertyTypeId,
                City = e.City,
                State = e.State,
                Cable = e.Cable,
                Streaming = e.Streaming,
                Pool = e.Pool,
                Jacuzzi = e.Jacuzzi,
                Security = e.Security,
                Parking = e.Parking,
                Pets = e.Pets,
                DogsOkay = e.DogsOkay,
                CatsOkay = e.CatsOkay,
                Smoking = e.Smoking,
                HighSpeedInternet = e.HighSpeedInternet,
                PropertyStatusId = e.PropertyStatusId,
                OfficeCode = e.OfficeCode,
                BuildingCodes = buildingCodes,
                RegionCodes = regionCodes,
                AreaCodes = areaCodes
            };
        }

        #region Tracker Mapping
        private static TrackerResponse ConvertEntityToModel(TrackerResponseEntity e)
        {
            return new TrackerResponse
            {
                TrackerResponseId = e.TrackerResponseId,
                TrackerDefinitionId = e.TrackerDefinitionId,
                PropertyId = e.PropertyId,
                ReservationId = e.ReservationId,
                OrganizationId = e.OrganizationId,
                OfficeId = e.OfficeId,
                OfficeName = e.OfficeName,
                TrackerContextId = (TrackerContextType)e.TrackerContextId,
                TrackerContextCode = e.TrackerContextCode,
                TrackerDisplayName = e.TrackerDisplayName,
                TrackerDescription = e.TrackerDescription,
                TrackerSortOrder = e.TrackerSortOrder,
                EntityTypeId = e.EntityTypeId,
                EntityTypeDescription = e.EntityTypeDescription,
                EntityId = e.EntityId,
                IsChecked = e.IsChecked,
                CheckedOn = e.CheckedOn,
                CheckedBy = e.CheckedBy,
                CreatedOn = e.CreatedOn,
                CreatedBy = e.CreatedBy,
                ModifiedOn = e.ModifiedOn,
                ModifiedBy = e.ModifiedBy
            };
        }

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

        private static TrackerResponseOption ConvertEntityToModel(TrackerResponseOptionEntity e)
        {
            return new TrackerResponseOption
            {
                TrackerResponseId = e.TrackerResponseId,
                TrackerDefinitionOptionId = e.TrackerDefinitionOptionId,
                PropertyId = e.PropertyId,
                ReservationId = e.ReservationId,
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
                EntityTypeId = e.EntityTypeId,
                EntityTypeDescription = e.EntityTypeDescription,
                EntityId = e.EntityId,
                IsChecked = e.IsChecked,
                CreatedOn = e.CreatedOn,
                CreatedBy = e.CreatedBy
            };
        }
        #endregion
    }
}
