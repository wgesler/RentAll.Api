namespace RentAll.Api.Dtos.Maintenances.WorkOrders;

public class UpdateWorkOrderItemDto
{
    public Guid WorkOrderItemId { get; set; }
    public Guid WorkOrderId { get; set; }
    public string? Description { get; set; }
    public Guid? ReceiptId { get; set; }
    public decimal LaborHours { get; set; }
    public decimal LaborCost { get; set; }
    public decimal ItemAmount { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (WorkOrderId == Guid.Empty)
            return (false, "Work order is required.");

        if (ItemAmount == 0)
            return (false, "Item amount cannot be zero.");

        return (true, null);
    }

    public WorkOrderItem ToModel(Guid currentUser)
    {
        return new WorkOrderItem
        {
            WorkOrderItemId = WorkOrderItemId,
            WorkOrderId = WorkOrderId,
            Description = Description,
            ReceiptId = ReceiptId,
            LaborHours = LaborHours,
            LaborCost = LaborCost,
            ItemAmount = ItemAmount
        };
    }
}
