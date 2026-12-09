namespace RentAll.Api.Controllers;

public partial class AccountingController
{
    #region Bill Payment Currency
    // A foreign-currency bill's USD amount is an estimate until it is paid. A payment that pays it in full (the only payment on
    // it, within FullPaymentTolerance of its USD amount) re-rates the bill so its USD amount is what was paid: paid at today's
    // rate, or later adjusted to the bank's amount. Partial payments, and payments after the first, use the bill's saved rate.
    private const decimal FullPaymentTolerance = 0.10m;

    private async Task RerateForeignBillsForPaymentAsync(IReadOnlyList<PaymentBillAllocation> allocations, Payment? existingPayment, DateOnly paymentDate)
    {
        foreach (var billAllocations in allocations.GroupBy(allocation => allocation.ReceiptId))
        {
            var bill = await _maintenanceRepository.GetReceiptByIdAsync(billAllocations.Key, CurrentOrganizationId);
            if (bill == null || bill.ExchangeRate is not > 0 || bill.ForeignAmount is not > 0 || bill.CurrencyId == (int)Currency.Usd)
                continue;

            var paying = billAllocations.Sum(allocation => allocation.Amount);
            var paidByThisPayment = existingPayment?.BillAllocations.Where(allocation => allocation.ReceiptId == billAllocations.Key).Sum(allocation => allocation.Amount) ?? 0m;
            var paidByOtherPayments = bill.PaidAmount - paidByThisPayment;
            if (paidByOtherPayments != 0 || paying <= 0 || paying == bill.Amount)
                continue;
            if (Math.Abs(paying - bill.Amount) > bill.Amount * FullPaymentTolerance)
                continue;

            RerateBillToUsdAmount(bill, paying, paymentDate);
            bill.ModifiedBy = CurrentUser;
            await _accountingManager.UpdateBillAsync(bill, CurrentUser);
        }
    }

    /// <summary>Sets the bill's USD amount and rate from what was paid; splits follow at the new rate and add up to the total.</summary>
    private static void RerateBillToUsdAmount(Receipt bill, decimal usdAmount, DateOnly rateDate)
    {
        var exchangeRate = Math.Round(usdAmount / bill.ForeignAmount!.Value, 12, MidpointRounding.AwayFromZero);
        bill.ExchangeRate = exchangeRate;
        bill.ExchangeRateDate = rateDate;
        bill.ExchangeRateRetrievedOn = DateTimeOffset.UtcNow;
        bill.Amount = usdAmount;

        var foreignSplits = bill.Splits.Where(split => split.ForeignAmount.HasValue).ToList();
        foreach (var split in foreignSplits)
            split.Amount = Math.Round(split.ForeignAmount!.Value * exchangeRate, 2, MidpointRounding.AwayFromZero);

        var splitsCoverBill = foreignSplits.Count > 0 && foreignSplits.Count == bill.Splits.Count && foreignSplits.Sum(split => split.ForeignAmount!.Value) == bill.ForeignAmount.Value;
        if (splitsCoverBill)
            foreignSplits[^1].Amount += usdAmount - foreignSplits.Sum(split => split.Amount);
    }
    #endregion
}
