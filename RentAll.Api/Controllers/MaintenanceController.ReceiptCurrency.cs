namespace RentAll.Api.Controllers;

public partial class MaintenanceController
{
    #region Receipt Currency Methods
    // What the user entered from the bank: a rate, or the USD amount (the rate is then worked out from it).
    private readonly record struct ReceiptRateEntry(decimal? ExchangeRate, decimal? UsdAmount)
    {
        public bool HasValue => ExchangeRate is > 0 || UsdAmount is > 0;
    }

    // A bill or receipt entered in another currency is saved in USD (journal entries, payments and checks use USD), with its
    // original amounts and the rate it was converted at: the rate or USD amount entered, otherwise today's rate.
    private async Task<IActionResult?> ConvertReceiptToUsdAsync(Receipt receipt, ReceiptRateEntry entry)
    {
        if (receipt.CurrencyId == (int)Currency.Usd)
            return null;

        foreach (var split in receipt.Splits)
            split.ForeignAmount = split.Amount;
        receipt.ForeignAmount = receipt.Amount;

        var (exchangeRate, rateDate, retrievedOn, errorResult) = await ResolveReceiptRateAsync(receipt, entry);
        if (errorResult != null)
            return errorResult;

        var paidInFull = receipt.PaidAmount != 0 && receipt.PaidAmount == receipt.Amount;
        var nativePaidAmount = receipt.PaidAmount;
        ApplyReceiptRate(receipt, exchangeRate, entry);
        receipt.PaidAmount = paidInFull ? receipt.Amount : ConvertReceiptAmountToUsd(nativePaidAmount, exchangeRate);
        SetReceiptRate(receipt, exchangeRate, rateDate, retrievedOn);
        return null;
    }

    // Edits to a converted bill or receipt are made in its own currency: USD is recalculated at the saved rate, or at the rate
    // or USD amount entered. A bill with a payment applied keeps its rate (editing the payment re-rates it). A USD one switched
    // to another currency is converted like a new one. An unpaid converted one can change currency: its amounts are taken as
    // being in the new currency. (A bill counts as converted when it has a rate and a currency other than USD.)
    private async Task<IActionResult?> RecalculateReceiptCurrencyAsync(Receipt receipt, Receipt existing, bool refreshExchangeRate, int? requestedCurrencyId, ReceiptRateEntry entry)
    {
        // A card receipt is paid by the card when it's saved: that doesn't lock it, and its paid amount follows its total.
        var hasPayment = existing.PaidAmount != 0 && existing.BankCardId is not > 0;
        var cardPaidInFull = existing.BankCardId is > 0 && existing.PaidAmount != 0 && existing.PaidAmount == existing.Amount;
        if (!existing.ExchangeRate.HasValue || existing.ExchangeRate.Value <= 0 || existing.CurrencyId == (int)Currency.Usd)
        {
            if (receipt.CurrencyId == (int)Currency.Usd)
                return null;
            if (hasPayment)
                return BadRequest("This bill has a payment applied, so its currency can't be changed.");
            if (cardPaidInFull)
                receipt.PaidAmount = receipt.Amount;
            return await ConvertReceiptToUsdAsync(receipt, entry);
        }

        if (requestedCurrencyId.HasValue && requestedCurrencyId.Value != existing.CurrencyId)
        {
            if (hasPayment)
                return BadRequest("This bill has a payment applied, so its currency can't be changed.");
            // A wrong currency: the amounts entered are in the new currency.
            foreach (var split in receipt.Splits)
            {
                if (split.ForeignAmount.HasValue)
                    split.Amount = split.ForeignAmount.Value;
                split.ForeignAmount = null;
            }
            if (receipt.ForeignAmount.HasValue)
                receipt.Amount = receipt.ForeignAmount.Value;
            receipt.ForeignAmount = null;
            if (cardPaidInFull)
                receipt.PaidAmount = receipt.Amount;
            receipt.CurrencyId = requestedCurrencyId.Value;
            // Switched to USD: no conversion, and the save clears the bill's rate.
            SetReceiptRate(receipt, null, null, null);
            if (receipt.CurrencyId == (int)Currency.Usd)
                return null;
            return await ConvertReceiptToUsdAsync(receipt, entry);
        }

        receipt.CurrencyId = existing.CurrencyId;
        var rateChanged = refreshExchangeRate || entry.UsdAmount is > 0 || (entry.ExchangeRate is > 0 && Math.Abs(entry.ExchangeRate.Value - existing.ExchangeRate.Value) > 0.0000000001m);
        if (hasPayment && rateChanged)
            return BadRequest("This bill has a payment applied, so its exchange rate can't be changed. Edit the payment to match the bank instead.");

        // Screens that don't send the original amounts keep them where the USD amount is unchanged.
        var existingSplitsById = existing.Splits.Where(split => split.ReceiptSplitId > 0).GroupBy(split => split.ReceiptSplitId).ToDictionary(group => group.Key, group => group.First());
        foreach (var split in receipt.Splits.Where(split => !split.ForeignAmount.HasValue && existingSplitsById.ContainsKey(split.ReceiptSplitId)))
        {
            var existingSplit = existingSplitsById[split.ReceiptSplitId];
            if (existingSplit.Amount == split.Amount)
                split.ForeignAmount = existingSplit.ForeignAmount;
        }
        if (!receipt.ForeignAmount.HasValue && receipt.Amount == existing.Amount)
            receipt.ForeignAmount = existing.ForeignAmount;

        if (!rateChanged)
        {
            ApplyReceiptExchangeRate(receipt, existing.ExchangeRate.Value);
            KeepSavedUsdAmountsForUnchangedLines(receipt, existing, existingSplitsById);
        }
        else
        {
            var (exchangeRate, rateDate, retrievedOn, errorResult) = await ResolveReceiptRateAsync(receipt, refreshExchangeRate && !entry.HasValue ? default : entry);
            if (errorResult != null)
                return errorResult;
            ApplyReceiptRate(receipt, exchangeRate, entry);
            SetReceiptRate(receipt, exchangeRate, rateDate, retrievedOn);
        }

        if (cardPaidInFull)
            receipt.PaidAmount = receipt.Amount;
        return null;
    }

    // At the same rate, lines whose original amount didn't change keep their saved USD amounts, so a bill re-rated to a
    // payment (splits adjusted to add up to it) doesn't drift by a cent when it is saved again.
    private static void KeepSavedUsdAmountsForUnchangedLines(Receipt receipt, Receipt existing, Dictionary<int, ReceiptSplit> existingSplitsById)
    {
        var allSplitsUnchanged = receipt.Splits.Count == existing.Splits.Count;
        foreach (var split in receipt.Splits)
        {
            if (existingSplitsById.TryGetValue(split.ReceiptSplitId, out var existingSplit) && split.ForeignAmount.HasValue && split.ForeignAmount == existingSplit.ForeignAmount)
                split.Amount = existingSplit.Amount;
            else
                allSplitsUnchanged = false;
        }

        if (allSplitsUnchanged && receipt.ForeignAmount.HasValue && receipt.ForeignAmount == existing.ForeignAmount)
            receipt.Amount = existing.Amount;
    }

    /// <summary>The USD amount entered (rate worked out from it), else the rate entered, else today's rate.</summary>
    private async Task<(decimal Rate, DateOnly RateDate, DateTimeOffset RetrievedOn, IActionResult? ErrorResult)> ResolveReceiptRateAsync(Receipt receipt, ReceiptRateEntry entry)
    {
        var now = DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        if (entry.UsdAmount is > 0 && receipt.ForeignAmount is > 0)
            return (Math.Round(entry.UsdAmount.Value / receipt.ForeignAmount.Value, 12, MidpointRounding.AwayFromZero), today, now, null);
        if (entry.ExchangeRate is > 0)
            return (Math.Round(entry.ExchangeRate.Value, 12, MidpointRounding.AwayFromZero), today, now, null);

        var currencyCode = ((Currency)receipt.CurrencyId).ToString().ToUpperInvariant();
        try
        {
            var quote = await _exchangeRateService.GetRateToUsdAsync(currencyCode);
            return (quote.Rate, quote.RateDate, quote.RetrievedOn, null);
        }
        catch (Exception ex)
        {
            LogApplicationError(ex, "ExchangeRate", receipt.OfficeId);
            return (0, today, now, BadRequest($"Not saved. The {currencyCode} to USD exchange rate could not be retrieved: {ex.Message}"));
        }
    }

    private static void ApplyReceiptRate(Receipt receipt, decimal exchangeRate, ReceiptRateEntry entry)
    {
        if (entry.UsdAmount is > 0 && receipt.ForeignAmount is > 0)
            ApplyReceiptUsdTotal(receipt, entry.UsdAmount.Value, exchangeRate);
        else
            ApplyReceiptExchangeRate(receipt, exchangeRate);
    }

    private static void SetReceiptRate(Receipt receipt, decimal? exchangeRate, DateOnly? rateDate, DateTimeOffset? retrievedOn)
    {
        receipt.ExchangeRate = exchangeRate;
        receipt.ExchangeRateDate = rateDate;
        receipt.ExchangeRateRetrievedOn = retrievedOn;
    }

    // Splits and the total in USD from their original amounts. The total follows the splits when they add up to it.
    private static void ApplyReceiptExchangeRate(Receipt receipt, decimal exchangeRate)
    {
        foreach (var split in receipt.Splits.Where(split => split.ForeignAmount.HasValue))
            split.Amount = ConvertReceiptAmountToUsd(split.ForeignAmount!.Value, exchangeRate);

        if (!receipt.ForeignAmount.HasValue)
            return;
        var foreignSplitTotal = receipt.Splits.Sum(split => split.ForeignAmount ?? 0);
        var splitsMatchTotal = receipt.Splits.Count > 0 && receipt.Splits.All(split => split.ForeignAmount.HasValue) && Math.Abs(foreignSplitTotal - receipt.ForeignAmount.Value) < 0.005m;
        receipt.Amount = splitsMatchTotal ? receipt.Splits.Sum(split => split.Amount) : ConvertReceiptAmountToUsd(receipt.ForeignAmount.Value, exchangeRate);
    }

    // The USD total is exactly the amount entered; the splits follow at the rate and the last one absorbs the rounding.
    private static void ApplyReceiptUsdTotal(Receipt receipt, decimal usdAmount, decimal exchangeRate)
    {
        var foreignSplits = receipt.Splits.Where(split => split.ForeignAmount.HasValue).ToList();
        foreach (var split in foreignSplits)
            split.Amount = ConvertReceiptAmountToUsd(split.ForeignAmount!.Value, exchangeRate);

        receipt.Amount = usdAmount;
        var splitsCoverTotal = foreignSplits.Count > 0 && foreignSplits.Count == receipt.Splits.Count && Math.Abs(foreignSplits.Sum(split => split.ForeignAmount!.Value) - receipt.ForeignAmount!.Value) < 0.005m;
        if (splitsCoverTotal)
            foreignSplits[^1].Amount += usdAmount - foreignSplits.Sum(split => split.Amount);
    }

    private static decimal ConvertReceiptAmountToUsd(decimal amount, decimal exchangeRate) => Math.Round(amount * exchangeRate, 2, MidpointRounding.AwayFromZero);
    #endregion
}
