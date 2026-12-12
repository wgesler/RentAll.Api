namespace RentAll.Domain.Models;

/// <summary>
/// What the user entered from the bank for a foreign-currency bill or receipt: a rate, or the USD amount (the rate is then worked out from it).
/// </summary>
public readonly record struct ReceiptRateEntry(decimal? ExchangeRate, decimal? UsdAmount)
{
    public bool HasValue => ExchangeRate is > 0 || UsdAmount is > 0;
}
