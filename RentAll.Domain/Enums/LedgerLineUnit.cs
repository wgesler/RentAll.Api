namespace RentAll.Domain.Enums;

/// <summary>What an invoice line's Quantity counts (Accounting.LedgerLineUnit). None is a flat line: Quantity 1 × Rate.</summary>
public enum LedgerLineUnit
{
    None = 0,
    Night = 1,
    Day = 2,
    Week = 3,
    EveryOtherWeek = 4,
    Month = 5,
    Quarter = 6,
    HalfYear = 7,
    Year = 8,
    Visit = 9,
    /// <summary>Days out of a 30-day month: Rate is the monthly rate, Amount = Rate × Quantity ÷ 30.</summary>
    ProratedDay = 10
}
