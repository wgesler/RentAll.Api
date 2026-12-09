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

    private static decimal ConvertToUsd(decimal amount, decimal exchangeRate) => Math.Round(amount * exchangeRate, 2, MidpointRounding.AwayFromZero);

    private static decimal ConvertFromUsd(decimal amount, decimal exchangeRate) => Math.Round(amount / exchangeRate, 2, MidpointRounding.AwayFromZero);
    #endregion
}
