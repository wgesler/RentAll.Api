namespace RentAll.Api.Dtos.Reservations.Reservations;

/// <summary>
/// Charge one of the tenant's saved Number cards; staff enter the amount (before surcharge) and pick the card.
/// The card type's surcharge is added on top.
/// </summary>
public class ChargeCardOnFileRequestDto
{
    public Guid ReservationId { get; set; }
    public decimal Amount { get; set; }
    public int? ContactCardId { get; set; }
    /// <summary>The invoices staff picked to pay (oldest first). Empty: all of the payer's unpaid invoices on the reservation.</summary>
    public List<Guid>? InvoiceIds { get; set; }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (ReservationId == Guid.Empty)
            return (false, "ReservationId is required");
        if (Amount <= 0)
            return (false, "Amount must be greater than zero.");
        if (decimal.Round(Amount, 2) != Amount)
            return (false, "Amount can have at most two decimal places.");
        return (true, null);
    }
}
