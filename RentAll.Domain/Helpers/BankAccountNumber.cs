namespace RentAll.Domain.Helpers;

/// <summary>
/// Bank account and card numbers: whether a value is a clear (unmasked) number, its digits, and its last four.
/// </summary>
public static class BankAccountNumber
{
    public static bool IsClear(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Contains('*', StringComparison.Ordinal))
            return false;

        var compact = value.Replace(" ", string.Empty, StringComparison.Ordinal).Replace("-", string.Empty, StringComparison.Ordinal);
        return compact.Length >= 4 && compact.All(char.IsDigit);
    }

    public static string? ClearOrNull(string? value)
        => IsClear(value) ? DigitsOnly(value!) : null;

    public static string DigitsOnly(string value)
        => new string(value.Where(char.IsDigit).ToArray());

    public static string LastFour(string cardNumber)
        => string.IsNullOrWhiteSpace(cardNumber)
            ? string.Empty
            : (cardNumber.Length <= 4 ? cardNumber : cardNumber[^4..]);
}
