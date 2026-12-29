namespace RentAll.Api.Dtos.Maintenances.WorkOrders;

public class CreateWorkOrderItemDto
{
    public Guid WorkOrderId { get; set; }
    public string? Description { get; set; }
    public Guid? ReceiptId { get; set; }
    public decimal LaborHours { get; set; }
    public decimal LaborCost { get; set; }
    public decimal ItemAmount { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (ReceiptId.HasValue && ReceiptId.Value == Guid.Empty)
            return (false, "Please select a valid receipt.");

        if (ItemAmount == 0)
            return (false, "Work order item amount cannot be zero.");

        return (true, null);
    }

    public WorkOrderItem ToModel(Guid currentUser)
    {
        return new WorkOrderItem
        {
            WorkOrderId = WorkOrderId,
            Description = Description,
            ReceiptId = ReceiptId,
            LaborHours = LaborHours,
            LaborCost = LaborCost,
            ItemAmount = ItemAmount
        };
    }
}
