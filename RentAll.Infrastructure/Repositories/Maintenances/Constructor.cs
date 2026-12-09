using Microsoft.Extensions.Options;
using RentAll.Domain.Configuration;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Models;
using RentAll.Infrastructure.Serialization;
using System.Text.Json;

namespace RentAll.Infrastructure.Repositories.Maintenances;

public partial class MaintenanceRepository : IMaintenanceRepository
{
    private static readonly JsonSerializerOptions JsonOptions = SqlColumnJsonSerializerOptions.CaseInsensitive;
    private readonly string _dbConnectionString;

    public MaintenanceRepository(IOptions<AppSettings> appSettings)
    {
        _dbConnectionString = appSettings.Value.DbConnections.Find(o => o.DbName.Equals("rentall", StringComparison.CurrentCultureIgnoreCase))!.ConnectionString;
    }

    private static Maintenance ConvertEntityToModel(MaintenanceEntity e)
    {
        return new Maintenance
        {
            MaintenanceId = e.MaintenanceId,
            OrganizationId = e.OrganizationId,
            OfficeId = e.OfficeId,
            OfficeName = e.OfficeName,
            PropertyId = e.PropertyId,
            PropertyCode = e.PropertyCode,
            InspectionCheckList = e.InspectionCheckList,
            Notes = e.Notes,
            IsActive = e.IsActive,
            IsDeleted = e.IsDeleted,
            CreatedOn = e.CreatedOn,
            CreatedBy = e.CreatedBy,
            ModifiedOn = e.ModifiedOn,
            ModifiedBy = e.ModifiedBy
        };
    }

    private static MaintenanceList ConvertEntityToModel(MaintenanceListEntity e)
    {
        return new MaintenanceList
        {
            MaintenanceId = e.MaintenanceId,
            OrganizationId = e.OrganizationId,
            OfficeId = e.OfficeId,
            OfficeName = e.OfficeName,
            PropertyId = e.PropertyId,
            PropertyCode = e.PropertyCode,
            InspectionCheckList = e.InspectionCheckList,
            Bedroom1 = (BedSizeType)e.BedroomId1,
            Bedroom2 = (BedSizeType)e.BedroomId2,
            Bedroom3 = (BedSizeType)e.BedroomId3,
            Bedroom4 = (BedSizeType)e.BedroomId4,
            PetsAllowed = e.PetsAllowed,
            Notes = e.Notes,
            IsActive = e.IsActive,
            IsDeleted = e.IsDeleted,
            CreatedOn = e.CreatedOn,
            CreatedBy = e.CreatedBy,
            ModifiedOn = e.ModifiedOn,
            ModifiedBy = e.ModifiedBy
        };
    }

    private static Appliance ConvertEntityToModel(ApplianceEntity e)
    {
        return new Appliance
        {
            ApplianceId = e.ApplianceId,
            PropertyId = e.PropertyId,
            ApplianceName = e.ApplianceName,
            Manufacturer = e.Manufacturer,
            ModelNo = e.ModelNo,
            SerialNo = e.SerialNo,
            DecalPath = e.DecalPath
        };
    }

    private static Utility ConvertEntityToModel(UtilityEntity e)
    {
        return new Utility
        {
            UtilityId = e.UtilityId,
            PropertyId = e.PropertyId,
            UtilityName = e.UtilityName,
            Phone = e.Phone,
            AccountName = e.AccountName,
            AccountNumber = e.AccountNumber,
            Notes = e.Notes
        };
    }

    private static MaintenanceItemList ConvertEntityToModel(MaintenanceItemListEntity e)
    {
        return new MaintenanceItemList
        {
            MaintenanceItemId = e.MaintenanceItemId,
            PropertyId = e.PropertyId,
            PropertyCode = e.PropertyCode,
            OfficeId = e.OfficeId,
            Name = e.Name,
            Notes = e.Notes,
            MonthsBetweenService = e.MonthsBetweenService,
            LastServicedOn = e.LastServicedOn
        };
    }

    private static MaintenanceItem ConvertEntityToModel(MaintenanceItemEntity e)
    {
        return new MaintenanceItem
        {
            MaintenanceItemId = e.MaintenanceItemId,
            PropertyId = e.PropertyId,
            Name = e.Name,
            Notes = e.Notes,
            MonthsBetweenService = e.MonthsBetweenService,
            LastServicedOn = e.LastServicedOn
        };
    }

    private static Inspection ConvertEntityToModel(InspectionEntity e)
    {
        return new Inspection
        {
            InspectionId = e.InspectionId,
            OrganizationId = e.OrganizationId,
            OfficeId = e.OfficeId,
            OfficeName = e.OfficeName,
            PropertyId = e.PropertyId,
            PropertyCode = e.PropertyCode,
            ReservationId = e.ReservationId,
            ReservationCode = e.ReservationCode,
            InspectionType = (InspectionType)e.InspectionTypeId,
            InspectionCheckList = e.InspectionCheckList,
            DocumentPath = e.DocumentPath,
            IsActive = e.IsActive,
            CreatedOn = e.CreatedOn,
            CreatedBy = e.CreatedBy,
            ModifiedOn = e.ModifiedOn,
            ModifiedBy = e.ModifiedBy,
            ModifiedByName = e.ModifiedByName
        };
    }

    private static Receipt ConvertEntityToModel(ReceiptEntity e)
    {
        var propertyIds = DeserializeReceiptPropertyIds(e.Properties);
        var splits = DeserializeReceiptSplits(e.Splits);

        return new Receipt
        {
            ReceiptId = e.ReceiptId,
            ReceiptCode = e.ReceiptCode,
            OrganizationId = e.OrganizationId,
            OfficeId = e.OfficeId,
            OfficeName = e.OfficeName,
            PropertyIds = propertyIds,
            ReceiptDate = e.ReceiptDate,
            DueDate = e.DueDate,
            AccountingPeriod = e.AccountingPeriod,
            BillNumber = e.BillNumber,
            Amount = e.Amount,
            ForeignAmount = e.ForeignAmount,
            Description = e.Description,
            BankCardId = e.BankCardId,
            VendorId = e.VendorId,
            VendorName = e.VendorName,
            PaidAmount = e.PaidAmount,
            CurrencyId = e.CurrencyId,
            ExchangeRate = e.ExchangeRate,
            ExchangeRateDate = e.ExchangeRateDate,
            ExchangeRateRetrievedOn = e.ExchangeRateRetrievedOn,
            PaidDate = e.PaidDate,
            PaymentDescription = e.PaymentDescription,
            Splits = splits,
            AgreementLineId = e.AgreementLineId,
            AgreementLineNotes = e.AgreementLineNotes,
            ReceiptPath = e.ReceiptPath,
            NoReceiptAvailable = e.NoReceiptAvailable,
            PaymentTypeId = e.PaymentTypeId,
            PostingStatusId = e.PostingStatusId,
            CheckPrinted = e.CheckPrinted,
            IsUtility = e.IsUtility,
            BusinessPrivate = e.BusinessPrivate,
            IsActive = e.IsActive,
            CreatedBy = e.CreatedBy,
            CreatedByName = e.CreatedByName,
            CreatedOn = e.CreatedOn,
            ModifiedBy = e.ModifiedBy,
            ModifiedOn = e.ModifiedOn,
            ModifiedByName = e.ModifiedByName,
            BankCardDisplayName = e.BankCardDisplayName
        };
    }

    private static List<Guid> DeserializeReceiptPropertyIds(string? propertiesJson)
    {
        if (string.IsNullOrWhiteSpace(propertiesJson))
            return new List<Guid>();

        try
        {
            var pairs = JsonSerializer.Deserialize<List<ReceiptPropertyIdJson>>(propertiesJson, JsonOptions);
            if (pairs != null && pairs.Count > 0)
            {
                return pairs
                    .Select(x => x.PropertyId)
                    .Distinct()
                    .ToList();
            }
        }
        catch
        {
            // Fallback to guid-array shape below.
        }

        try
        {
            return (JsonSerializer.Deserialize<List<Guid>>(propertiesJson, JsonOptions) ?? new List<Guid>())
                .Distinct()
                .ToList();
        }
        catch
        {
            return new List<Guid>();
        }
    }

    private static List<ReceiptSplit> DeserializeReceiptSplits(string? splitsJson)
    {
        if (string.IsNullOrWhiteSpace(splitsJson))
            return new List<ReceiptSplit>();

        try
        {
            var splitRows = JsonSerializer.Deserialize<List<ReceiptSplitJson>>(splitsJson, JsonOptions) ?? new List<ReceiptSplitJson>();
            return splitRows.Select(split => new ReceiptSplit
            {
                ReceiptSplitId = split.ReceiptSplitId ?? 0,
                Amount = split.Amount,
                ForeignAmount = split.ForeignAmount,
                Description = split.Description,
                WorkOrder = split.WorkOrder,
                PropertyId = split.PropertyId == Guid.Empty ? null : split.PropertyId,
                WorkOrderId = split.WorkOrderId,
                ReceiptTypeId = split.ReceiptTypeId ?? (int)ReceiptType.Tenant,
                ChartOfAccountId = split.ChartOfAccountId is > 0 ? split.ChartOfAccountId : null,
                AgreementLineId = split.AgreementLineId is > 0 ? split.AgreementLineId : null,
            }).ToList();
        }
        catch
        {
            return new List<ReceiptSplit>();
        }
    }

    private static ReceiptSplit ConvertEntityToModel(ReceiptSplitEntity e)
    {
        return new ReceiptSplit
        {
            ReceiptSplitId = e.ReceiptSplitId,
            Amount = e.Amount,
            ForeignAmount = e.ForeignAmount,
            Description = e.Description,
            ReceiptTypeId = e.ReceiptTypeId,
            PropertyId = e.PropertyId == Guid.Empty ? null : e.PropertyId,
            WorkOrderId = e.WorkOrderId,
            WorkOrderCode = e.WorkOrderCode,
            WorkOrder = e.WorkOrderCode,
            ChartOfAccountId = e.ChartOfAccountId,
            AgreementLineId = e.AgreementLineId,
            ChartOfAccountDisplayName = e.ChartOfAccountDisplayName
        };
    }

    private static string SerializeReceiptSplits(List<ReceiptSplit>? splits)
    {
        var rows = (splits ?? new List<ReceiptSplit>()).Select(split => new ReceiptSplitJson
        {
            ReceiptSplitId = split.ReceiptSplitId > 0 ? split.ReceiptSplitId : null,
            Amount = split.Amount,
            ForeignAmount = split.ForeignAmount,
            Description = split.Description,
            WorkOrder = split.WorkOrderCode ?? split.WorkOrder,
            PropertyId = split.PropertyId == Guid.Empty ? null : split.PropertyId,
            WorkOrderId = split.WorkOrderId,
            ReceiptTypeId = split.ReceiptTypeId,
            ChartOfAccountId = split.ChartOfAccountId is > 0 ? split.ChartOfAccountId : null,
            AgreementLineId = split.AgreementLineId is > 0 ? split.AgreementLineId : null
        }).ToList();

        return JsonSerializer.Serialize(rows, JsonOptions);
    }

    private static string SerializeReceiptPropertyIds(List<Guid>? properties)
    {
        var propertyIds = (properties ?? new List<Guid>())
            .Distinct()
            .ToList();

        var pairs = propertyIds
            .Select(id => new ReceiptPropertyIdJson { PropertyId = id })
            .ToList();

        return JsonSerializer.Serialize(pairs, JsonOptions);
    }

    private sealed class ReceiptPropertyIdJson
    {
        public Guid PropertyId { get; set; }
    }

    private sealed class ReceiptSplitJson
    {
        public int? ReceiptSplitId { get; set; }
        public decimal Amount { get; set; }
        public decimal? ForeignAmount { get; set; }
        public string? Description { get; set; }
        public string? WorkOrder { get; set; }
        public Guid? PropertyId { get; set; }
        public Guid? WorkOrderId { get; set; }
        public int? ReceiptTypeId { get; set; }
        public int? ChartOfAccountId { get; set; }
        public int? AgreementLineId { get; set; }
    }

    private static WorkOrder ConvertEntityToModel(WorkOrderEntity e)
    {
        List<WorkOrderItem> items = new List<WorkOrderItem>();
        if (!string.IsNullOrWhiteSpace(e.WorkOrderItems))
        {
            try
            {
                var entityItems = JsonSerializer.Deserialize<List<WorkOrderItemEntity>>(e.WorkOrderItems, JsonOptions) ?? new List<WorkOrderItemEntity>();
                items = entityItems.Select(ConvertWorkOrderItemEntityToModel).ToList();
            }
            catch
            {
                items = new List<WorkOrderItem>();
            }
        }

        return new WorkOrder
        {
            WorkOrderId = e.WorkOrderId,
            OrganizationId = e.OrganizationId,
            OfficeId = e.OfficeId,
            OfficeName = e.OfficeName,
            PropertyId = e.PropertyId,
            PropertyCode = e.PropertyCode,
            ReservationId = e.ReservationId,
            ReservationCode = e.ReservationCode,
            WorkOrderCode = e.WorkOrderCode,
            Title = e.Title,
            Description = e.Description,
            Amount = e.Amount,
            WorkOrderType = (WorkOrderType)e.WorkOrderTypeId,
            ApplyMarkup = e.ApplyMarkup,
            WorkOrderDate = e.WorkOrderDate,
            AccountingPeriod = e.AccountingPeriod,
            UseDepartureFee = e.UseDepartureFee,
            EnteredInQb = e.EnteredInQb,
            PostingStatusId = e.PostingStatusId,
            BusinessPrivate = e.BusinessPrivate,
            WorkOrderItems = items,
            IsActive = e.IsActive,
            CreatedBy = e.CreatedBy,
            CreatedByName = e.CreatedByName,
            CreatedOn = e.CreatedOn,
            ModifiedBy = e.ModifiedBy,
            ModifiedOn = e.ModifiedOn,
            ModifiedByName = e.ModifiedByName
        };
    }

    private static WorkOrderItem ConvertWorkOrderItemEntityToModel(WorkOrderItemEntity e)
    {
        return new WorkOrderItem
        {
            WorkOrderItemId = e.WorkOrderItemId,
            WorkOrderId = e.WorkOrderId,
            Description = e.Description,
            ReceiptId = e.ReceiptId,
            LaborHours = e.LaborHours,
            LaborCost = e.LaborCost,
            ItemAmount = e.ItemAmount
        };
    }

}
