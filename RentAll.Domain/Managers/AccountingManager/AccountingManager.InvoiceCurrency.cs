using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Models;

namespace RentAll.Domain.Managers;

public partial class AccountingManager
{
    #region Invoice Currency
    // A converted invoice holds USD amounts with the originals in ForeignAmount / ForeignRate. Company markup and referral
    // rules are worked out in the reservation's currency (a flat referral fee is entered in it) and converted at the invoice's rate.
    private static async Task ApplyInInvoiceCurrencyAsync(Invoice invoice, Func<Task> action)
    {
        if (invoice.ExchangeRate is not > 0 || invoice.LedgerLines == null)
        {
            await action();
            return;
        }

        var exchangeRate = invoice.ExchangeRate.Value;
        var saved = new Dictionary<LedgerLine, (decimal UsdAmount, decimal? UsdRate, decimal NativeAmount, decimal? NativeRate)>(ReferenceEqualityComparer.Instance);
        foreach (var line in invoice.LedgerLines)
        {
            var nativeAmount = line.ForeignAmount ?? ConvertFromUsd(line.Amount, exchangeRate);
            var nativeRate = line.ForeignRate ?? (line.Rate.HasValue ? ConvertFromUsd(line.Rate.Value, exchangeRate) : null);
            saved[line] = (line.Amount, line.Rate, nativeAmount, nativeRate);
            line.Amount = nativeAmount;
            line.Rate = nativeRate;
        }

        try
        {
            await action();
        }
        finally
        {
            foreach (var line in invoice.LedgerLines)
            {
                var nativeAmount = line.Amount;
                var nativeRate = line.Rate;
                line.ForeignAmount = nativeAmount;
                line.ForeignRate = nativeRate;
                // Lines the rules left alone keep their saved USD amounts.
                if (saved.TryGetValue(line, out var original) && original.NativeAmount == nativeAmount && original.NativeRate == nativeRate)
                {
                    line.Amount = original.UsdAmount;
                    line.Rate = original.UsdRate;
                    continue;
                }
                line.Amount = ConvertToUsd(nativeAmount, exchangeRate);
                line.Rate = nativeRate.HasValue ? ConvertToUsd(nativeRate.Value, exchangeRate) : null;
            }
        }
    }

    /// <summary>Rent lines of a converted invoice in the reservation's currency, for referral calculations (copies; the invoice is unchanged).</summary>
    private static List<LedgerLine> ToInvoiceCurrencyLines(Invoice invoice, IReadOnlyList<LedgerLine> lines)
    {
        if (invoice.ExchangeRate is not > 0)
            return lines.ToList();

        var exchangeRate = invoice.ExchangeRate.Value;
        return lines.Select(line => new LedgerLine
        {
            LedgerLineId = line.LedgerLineId,
            InvoiceId = line.InvoiceId,
            LineNumber = line.LineNumber,
            ReservationId = line.ReservationId,
            CostCodeId = line.CostCodeId,
            TransactionType = line.TransactionType,
            Amount = line.ForeignAmount ?? ConvertFromUsd(line.Amount, exchangeRate),
            Description = line.Description,
            Quantity = line.Quantity,
            Unit = line.Unit,
            Rate = line.ForeignRate ?? (line.Rate.HasValue ? ConvertFromUsd(line.Rate.Value, exchangeRate) : null),
            LedgerLineDate = line.LedgerLineDate
        }).ToList();
    }

    /// <summary>New lines built in the reservation's currency: keep the originals and convert to USD at the invoice's rate.</summary>
    private static void ConvertNewLinesToUsd(Invoice invoice, IEnumerable<LedgerLine> lines)
    {
        if (invoice.ExchangeRate is not > 0)
            return;

        var exchangeRate = invoice.ExchangeRate.Value;
        foreach (var line in lines)
        {
            line.ForeignAmount = line.Amount;
            line.ForeignRate = line.Rate;
            line.Amount = ConvertToUsd(line.Amount, exchangeRate);
            line.Rate = line.Rate.HasValue ? ConvertToUsd(line.Rate.Value, exchangeRate) : null;
        }
    }

    private static void CopyInvoiceCurrency(Invoice source, Invoice target)
    {
        target.CurrencyId = source.CurrencyId;
        target.ExchangeRate = source.ExchangeRate;
        target.ExchangeRateDate = source.ExchangeRateDate;
        target.ExchangeRateRetrievedOn = source.ExchangeRateRetrievedOn;
    }

    /// <summary>
    /// A new invoice on a foreign-currency reservation: gets today's rate to USD and stores the USD amounts with the originals.
    /// Returns an error message (nothing saved) when the rate can't be retrieved.
    /// </summary>
    public async Task<string?> ConvertInvoiceToUsdAsync(Invoice invoice, bool amountsInUsd = false)
    {
        invoice.CurrencyId = (int)Currency.Usd;
        if (!invoice.ReservationId.HasValue || invoice.ReservationId.Value == Guid.Empty)
            return null;

        var reservation = await _reservationRepository.GetReservationByIdAsync(invoice.ReservationId.Value, invoice.OrganizationId);
        if (reservation == null || reservation.Currency == Currency.Usd)
            return null;

        var currencyCode = reservation.Currency.ToString().ToUpperInvariant();
        ExchangeRateQuote quote;
        try
        {
            quote = await RequireExchangeRateService().GetRateToUsdAsync(currencyCode);
        }
        catch (Exception ex)
        {
            LogApplicationDiagnostic("ExchangeRate", ex.Message, ex, invoice.OrganizationId, invoice.OfficeId);
            return $"The invoice was not saved because the {currencyCode} to USD exchange rate could not be loaded. Please try again later, or contact your administrator.";
        }

        invoice.CurrencyId = (int)reservation.Currency;
        invoice.ExchangeRate = quote.Rate;
        invoice.ExchangeRateDate = quote.RateDate;
        invoice.ExchangeRateRetrievedOn = quote.RetrievedOn;
        if (amountsInUsd)
        {
            SetForeignAmountsFromUsd(invoice, quote.Rate);
            return null;
        }

        var originalLineTotal = invoice.LedgerLines.Sum(line => line.Amount);
        var totalMatchesLines = invoice.LedgerLines.Count > 0 && Math.Abs(originalLineTotal - invoice.TotalAmount) < 0.005m;
        foreach (var line in invoice.LedgerLines)
        {
            line.ForeignAmount = line.Amount;
            line.ForeignRate = line.Rate;
            line.Amount = ConvertToUsd(line.Amount, quote.Rate);
            if (line.Rate.HasValue)
                line.Rate = ConvertToUsd(line.Rate.Value, quote.Rate);
        }

        invoice.TotalAmount = totalMatchesLines ? invoice.LedgerLines.Sum(line => line.Amount) : ConvertToUsd(invoice.TotalAmount, quote.Rate);
        invoice.PaidAmount = ConvertToUsd(invoice.PaidAmount, quote.Rate);
        return null;
    }

    /// <summary>USD amounts stay as sent; each line's reservation-currency amount is worked out at the rate.</summary>
    private static void SetForeignAmountsFromUsd(Invoice invoice, decimal exchangeRate)
    {
        foreach (var line in invoice.LedgerLines)
        {
            line.ForeignAmount = Math.Round(line.Amount / exchangeRate, 2, MidpointRounding.AwayFromZero);
            line.ForeignRate = line.Rate.HasValue ? Math.Round(line.Rate.Value / exchangeRate, 2, MidpointRounding.AwayFromZero) : null;
        }
    }

    // A converted invoice is edited in its own currency: USD is recalculated from each line's original amount, at the saved
    // rate or (when asked) today's rate. With a payment applied the rate can't change.
    public async Task<string?> RecalculateConvertedInvoiceAsync(Invoice invoice, Invoice existingInvoice, bool refreshExchangeRate, bool amountsInUsd = false)
    {
        if (!existingInvoice.ExchangeRate.HasValue || existingInvoice.ExchangeRate.Value <= 0)
        {
            // A USD-amount invoice (work order) on a foreign reservation that was saved in USD: converted like a new one while unpaid.
            if (amountsInUsd && existingInvoice.PaidAmount == 0)
                return await ConvertInvoiceToUsdAsync(invoice, true);
            return null;
        }

        var hasPayment = existingInvoice.PaidAmount != 0;
        if (hasPayment && refreshExchangeRate)
            return "This invoice has a payment applied, so its exchange rate cannot be changed.";

        var exchangeRate = existingInvoice.ExchangeRate.Value;
        if (refreshExchangeRate)
        {
            var currencyCode = ((Currency)existingInvoice.CurrencyId).ToString().ToUpperInvariant();
            ExchangeRateQuote quote;
            try
            {
                quote = await RequireExchangeRateService().GetRateToUsdAsync(currencyCode);
            }
            catch (Exception ex)
            {
                LogApplicationDiagnostic("ExchangeRate", ex.Message, ex, invoice.OrganizationId, invoice.OfficeId);
                return $"The invoice was not saved because the {currencyCode} to USD exchange rate could not be loaded. Please try again later, or contact your administrator.";
            }
            exchangeRate = quote.Rate;
            invoice.ExchangeRate = quote.Rate;
            invoice.ExchangeRateDate = quote.RateDate;
            invoice.ExchangeRateRetrievedOn = quote.RetrievedOn;
        }

        if (amountsInUsd)
        {
            SetForeignAmountsFromUsd(invoice, exchangeRate);
            invoice.CurrencyId = existingInvoice.CurrencyId;
            return null;
        }

        // Screens that don't send the original amounts keep them on lines whose USD amount is unchanged.
        var existingLinesById = existingInvoice.LedgerLines.Where(line => line.LedgerLineId != Guid.Empty).ToDictionary(line => line.LedgerLineId);
        foreach (var line in invoice.LedgerLines.Where(line => !line.ForeignAmount.HasValue && existingLinesById.ContainsKey(line.LedgerLineId)))
        {
            var existingLine = existingLinesById[line.LedgerLineId];
            if (existingLine.Amount == line.Amount)
            {
                line.ForeignAmount = existingLine.ForeignAmount;
                line.ForeignRate = existingLine.ForeignRate;
            }
        }

        var sentLineTotal = invoice.LedgerLines.Sum(line => line.Amount);
        foreach (var line in invoice.LedgerLines)
        {
            if (line.ForeignAmount.HasValue)
                line.Amount = ConvertToUsd(line.ForeignAmount.Value, exchangeRate);
            if (line.ForeignRate.HasValue)
                line.Rate = ConvertToUsd(line.ForeignRate.Value, exchangeRate);
        }
        var recalculatedLineTotal = invoice.LedgerLines.Sum(line => line.Amount);
        invoice.TotalAmount += recalculatedLineTotal - sentLineTotal;
        invoice.CurrencyId = existingInvoice.CurrencyId;
        return null;
    }

    private IExchangeRateService RequireExchangeRateService() => _exchangeRateService ?? throw new InvalidOperationException("Exchange rate service is not available.");

    private static decimal ConvertToUsd(decimal amount, decimal exchangeRate) => Math.Round(amount * exchangeRate, 2, MidpointRounding.AwayFromZero);

    private static decimal ConvertFromUsd(decimal amount, decimal exchangeRate) => Math.Round(amount / exchangeRate, 2, MidpointRounding.AwayFromZero);
    #endregion
}
