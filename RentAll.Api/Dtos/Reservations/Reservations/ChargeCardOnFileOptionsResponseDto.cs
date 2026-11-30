namespace RentAll.Api.Dtos.Reservations.Reservations;

/// <summary>What the Charge Card on File dialog offers: the tenant's chargeable cards (default first) and the balance.</summary>
public class ChargeCardOnFileOptionsResponseDto
{
    public List<ChargeCardOptionDto> Cards { get; set; } = new();
    public decimal BalanceDue { get; set; }
    public List<ChargeCardInvoiceDueDto> Invoices { get; set; } = new();
}

public class ChargeCardInvoiceDueDto
{
    public Guid InvoiceId { get; set; }
    public string InvoiceCode { get; set; } = string.Empty;
    public decimal BalanceDue { get; set; }
}

public class ChargeCardOptionDto
{
    public int ContactCardId { get; set; }
    public string Label { get; set; } = string.Empty;
    public int CardTypeId { get; set; }
    public string? ExpirationDate { get; set; }
    public decimal SurchargePercent { get; set; }
    public bool IsDefault { get; set; }
}
