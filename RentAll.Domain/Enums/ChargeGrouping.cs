namespace RentAll.Domain.Enums;

/// <summary>How a client's charges are grouped when billed (Accounting.ChargeGrouping).</summary>
public enum ChargeGrouping
{
    Invoice = 0,
    Reservation = 1,
    Client = 2
}
