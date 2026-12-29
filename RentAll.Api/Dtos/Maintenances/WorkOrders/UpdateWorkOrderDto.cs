namespace RentAll.Api.Dtos.Maintenances.WorkOrders;

using RentAll.Domain.Enums;

public class UpdateWorkOrderDto
{
    public Guid WorkOrderId { get; set; }
    public Guid OrganizationId { get; set; }
    public int OfficeId { get; set; }
    public Guid? PropertyId { get; set; }
    public Guid? ReservationId { get; set; }
    public string? ReservationCode { get; set; }
    public string WorkOrderCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int WorkOrderTypeId { get; set; }
    public bool ApplyMarkup { get; set; }
    public DateOnly WorkOrderDate { get; set; }
    public DateOnly AccountingPeriod { get; set; }
    public bool UseDepartureFee { get; set; } = true;
    public bool EnteredInQb { get; set; }
    public bool BusinessPrivate { get; set; }
    public List<UpdateWorkOrderItemDto> WorkOrderItems { get; set; } = new List<UpdateWorkOrderItemDto>();
    public bool IsActive { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (WorkOrderId == Guid.Empty)
            return (false, "Work order is required.");

        if (OrganizationId == Guid.Empty)
            return (false, "Organization is required.");

        if (OfficeId <= 0)
            return (false, "Office is required.");

        if (PropertyId == Guid.Empty)
            PropertyId = null;

        var requiresPropertyId = WorkOrderTypeId != (int)WorkOrderType.Company;
        if (requiresPropertyId && !PropertyId.HasValue)
            return (false, "Property is required.");

        if (string.IsNullOrWhiteSpace(WorkOrderCode))
            return (false, "Work order number is required.");

        if (string.IsNullOrWhiteSpace(Title))
            return (false, "Title is required.");

        if (string.IsNullOrWhiteSpace(Description))
            return (false, "Description is required.");

        if (!Enum.IsDefined(typeof(WorkOrderType), WorkOrderTypeId))
            return (false, "Please select a valid work order type.");

        if (WorkOrderItems != null)
        {
            foreach (var item in WorkOrderItems)
            {
                var (isValid, errorMessage) = item.IsValid();
                if (!isValid)
                    return (false, $"Please correct the work order items. {errorMessage}");
            }
        }

        return (true, null);
    }

    public WorkOrder ToModel(Guid currentUser)
    {
        return new WorkOrder
        {
            WorkOrderId = WorkOrderId,
            OrganizationId = OrganizationId,
            OfficeId = OfficeId,
            PropertyId = PropertyId is { } id && id != Guid.Empty ? id : null,
            ReservationId = ReservationId,
            ReservationCode = ReservationCode,
            WorkOrderCode = WorkOrderCode,
            Title = Title,
            Description = Description,
            WorkOrderType = (WorkOrderType)WorkOrderTypeId,
            ApplyMarkup = ApplyMarkup,
            WorkOrderDate = WorkOrderDate,
            AccountingPeriod = AccountingPeriod == default
                ? new DateOnly(WorkOrderDate.Year, WorkOrderDate.Month, 1)
                : AccountingPeriod,
            UseDepartureFee = UseDepartureFee,
            EnteredInQb = EnteredInQb,
            BusinessPrivate = BusinessPrivate,
            WorkOrderItems = WorkOrderItems?.Select(l => l.ToModel(currentUser)).ToList() ?? new List<WorkOrderItem>(),
            IsActive = IsActive,
            ModifiedBy = currentUser
        };
    }
}
