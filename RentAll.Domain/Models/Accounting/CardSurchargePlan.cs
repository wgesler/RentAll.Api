namespace RentAll.Domain.Models;

/// <summary>
/// How a card charge is split across a reservation's unpaid invoices, oldest first: each invoice's share of the
/// amount staff entered, plus that card type's surcharge on the share.
/// </summary>
public class CardSurchargePlan
{
    public decimal SurchargePercent { get; set; }
    public int SurchargeCostCodeId { get; set; }
    public List<CardSurchargePlanItem> Items { get; set; } = new();
    public decimal ChargeAmount => Items.Sum(item => item.ChargeAmount);
    public decimal SurchargeAmount => Items.Sum(item => item.SurchargeAmount);
    public decimal TotalAmount => ChargeAmount + SurchargeAmount;
}

public class CardSurchargePlanItem
{
    public Guid InvoiceId { get; set; }
    public string InvoiceCode { get; set; } = string.Empty;
    public decimal ChargeAmount { get; set; }
    public decimal SurchargeAmount { get; set; }
}
