namespace RentAll.Api.Controllers;

public partial class MaintenanceController
{
    #region Receipt Currency Methods
    // A bill or receipt entered in another currency is saved in USD (journal entries, payments and checks use USD), with its
    // original amounts and the rate it was converted at.
    private async Task<IActionResult?> ConvertReceiptToUsdAsync(Receipt receipt)
    {
        if (receipt.CurrencyId == (int)Currency.Usd)
            return null;

        var (quote, errorResult) = await GetReceiptRateToUsdAsync(receipt);
        if (errorResult != null)
            return errorResult;

        foreach (var split in receipt.Splits)
            split.ForeignAmount = split.Amount;
        receipt.ForeignAmount = receipt.Amount;
        var paidInFull = receipt.PaidAmount != 0 && receipt.PaidAmount == receipt.Amount;
        ApplyReceiptExchangeRate(receipt, quote!.Rate);
        receipt.PaidAmount = paidInFull ? receipt.Amount : ConvertReceiptAmountToUsd(receipt.PaidAmount, quote.Rate);
        receipt.ExchangeRate = quote.Rate;
        receipt.ExchangeRateDate = quote.RateDate;
        receipt.ExchangeRateRetrievedOn = quote.RetrievedOn;
        return null;
    }

    // Edits to a converted bill or receipt are made in its own currency: USD is recalculated at the saved rate or (when asked)
    // today's rate. Once paid the rate can't change. A USD one switched to another currency is converted like a new one.
    // An unpaid converted one can change currency: its amounts are taken as being in the new currency, at today's rate.
    // (A bill counts as converted when it has a rate and a currency other than USD.)
    private async Task<IActionResult?> RecalculateReceiptCurrencyAsync(Receipt receipt, Receipt existing, bool refreshExchangeRate, int? requestedCurrencyId)
    {
        var hasPayment = existing.PaidAmount != 0;
        if (!existing.ExchangeRate.HasValue || existing.ExchangeRate.Value <= 0 || existing.CurrencyId == (int)Currency.Usd)
        {
            if (receipt.CurrencyId == (int)Currency.Usd)
                return null;
            if (hasPayment)
                return BadRequest("This bill has a payment applied, so its currency can't be changed.");
            return await ConvertReceiptToUsdAsync(receipt);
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
            receipt.CurrencyId = requestedCurrencyId.Value;
            // Switched to USD: no conversion, and the save clears the bill's rate.
            receipt.ExchangeRate = null;
            receipt.ExchangeRateDate = null;
            receipt.ExchangeRateRetrievedOn = null;
            if (receipt.CurrencyId == (int)Currency.Usd)
                return null;
            return await ConvertReceiptToUsdAsync(receipt);
        }

        receipt.CurrencyId = existing.CurrencyId;
        if (hasPayment && refreshExchangeRate)
            return BadRequest("This bill has a payment applied, so its exchange rate can't be changed.");

        var exchangeRate = existing.ExchangeRate.Value;
        if (refreshExchangeRate)
        {
            var (quote, errorResult) = await GetReceiptRateToUsdAsync(receipt);
            if (errorResult != null)
                return errorResult;
            exchangeRate = quote!.Rate;
            receipt.ExchangeRate = quote.Rate;
            receipt.ExchangeRateDate = quote.RateDate;
            receipt.ExchangeRateRetrievedOn = quote.RetrievedOn;
        }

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

        var paidInFull = existing.PaidAmount != 0 && existing.PaidAmount == existing.Amount && existing.BankCardId is > 0;
        ApplyReceiptExchangeRate(receipt, exchangeRate);
        if (paidInFull)
            receipt.PaidAmount = receipt.Amount;
        return null;
    }

    private async Task<(ExchangeRateQuote? Quote, IActionResult? ErrorResult)> GetReceiptRateToUsdAsync(Receipt receipt)
    {
        var currencyCode = ((Currency)receipt.CurrencyId).ToString().ToUpperInvariant();
        try
        {
            return (await _exchangeRateService.GetRateToUsdAsync(currencyCode), null);
        }
        catch (Exception ex)
        {
            LogApplicationError(ex, "ExchangeRate", receipt.OfficeId);
            return (null, BadRequest($"Not saved. The {currencyCode} to USD exchange rate could not be retrieved: {ex.Message}"));
        }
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

    private static decimal ConvertReceiptAmountToUsd(decimal amount, decimal exchangeRate) => Math.Round(amount * exchangeRate, 2, MidpointRounding.AwayFromZero);
    #endregion
}
