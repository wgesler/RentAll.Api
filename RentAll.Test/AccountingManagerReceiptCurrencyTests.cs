using Moq;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;

namespace RentAll.Test;

/// <summary>
/// AccountingManager receipt/bill currency: converting to USD (rate entered, USD amount entered, or today's rate) and editing a converted bill.
/// </summary>
public class AccountingManagerReceiptCurrencyTests
{
    private readonly Mock<IExchangeRateService> _exchangeRateService = new();

    #region Convert

    [Fact]
    public async Task UsdReceiptIsLeftAlone()
    {
        var receipt = new Receipt { CurrencyId = (int)Currency.Usd, Amount = 100m };

        var error = await CreateManager().ConvertReceiptToUsdAsync(receipt, new ReceiptRateEntry(0.75m, null));

        Assert.Null(error);
        Assert.Equal(100m, receipt.Amount);
        Assert.Null(receipt.ForeignAmount);
        Assert.Null(receipt.ExchangeRate);
    }

    [Fact]
    public async Task EnteredRateConvertsSplitsAndTotal()
    {
        var receipt = new Receipt { CurrencyId = (int)Currency.Cad, Amount = 100m, Splits = new List<ReceiptSplit> { new() { Amount = 60m }, new() { Amount = 40m } } };

        var error = await CreateManager().ConvertReceiptToUsdAsync(receipt, new ReceiptRateEntry(0.75m, null));

        Assert.Null(error);
        Assert.Equal(100m, receipt.ForeignAmount);
        Assert.Equal(75m, receipt.Amount);
        Assert.Equal(new decimal?[] { 60m, 40m }, receipt.Splits.Select(s => s.ForeignAmount).ToArray());
        Assert.Equal(new[] { 45m, 30m }, receipt.Splits.Select(s => s.Amount).ToArray());
        Assert.Equal(0.75m, receipt.ExchangeRate);
        Assert.NotNull(receipt.ExchangeRateDate);
        _exchangeRateService.Verify(s => s.GetRateToUsdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EnteredUsdAmountIsExactAndLastSplitAbsorbsRounding()
    {
        var receipt = new Receipt { CurrencyId = (int)Currency.Cad, Amount = 3m, Splits = new List<ReceiptSplit> { new() { Amount = 1m }, new() { Amount = 1m }, new() { Amount = 1m } } };

        await CreateManager().ConvertReceiptToUsdAsync(receipt, new ReceiptRateEntry(null, 1.00m));

        Assert.Equal(1.00m, receipt.Amount);
        Assert.Equal(new[] { 0.33m, 0.33m, 0.34m }, receipt.Splits.Select(s => s.Amount).ToArray());
        Assert.Equal(0.333333333333m, receipt.ExchangeRate);
    }

    [Fact]
    public async Task NothingEnteredUsesTodaysRate()
    {
        var rateDate = new DateOnly(2026, 12, 1);
        var retrievedOn = new DateTimeOffset(2026, 12, 1, 15, 0, 0, TimeSpan.Zero);
        _exchangeRateService.Setup(s => s.GetRateToUsdAsync("CAD", It.IsAny<CancellationToken>())).ReturnsAsync(new ExchangeRateQuote { Rate = 0.7m, RateDate = rateDate, RetrievedOn = retrievedOn });
        var receipt = new Receipt { CurrencyId = (int)Currency.Cad, Amount = 50m };

        var error = await CreateManager().ConvertReceiptToUsdAsync(receipt, default);

        Assert.Null(error);
        Assert.Equal(35m, receipt.Amount);
        Assert.Equal(0.7m, receipt.ExchangeRate);
        Assert.Equal(rateDate, receipt.ExchangeRateDate);
        Assert.Equal(retrievedOn, receipt.ExchangeRateRetrievedOn);
    }

    [Fact]
    public async Task RateServiceFailureIsReported()
    {
        _exchangeRateService.Setup(s => s.GetRateToUsdAsync("CAD", It.IsAny<CancellationToken>())).ThrowsAsync(new Exception("timeout"));
        var receipt = new Receipt { CurrencyId = (int)Currency.Cad, Amount = 50m };

        var error = await CreateManager().ConvertReceiptToUsdAsync(receipt, default);

        Assert.Equal("The receipt was not saved because the CAD to USD exchange rate could not be loaded. Please try again later, or contact your administrator.", error);
    }

    [Theory]
    [InlineData(100, 75)]
    [InlineData(40, 30)]
    public async Task PaidAmountFollows(int paid, int expectedPaid)
    {
        var receipt = new Receipt { CurrencyId = (int)Currency.Cad, Amount = 100m, PaidAmount = paid };

        await CreateManager().ConvertReceiptToUsdAsync(receipt, new ReceiptRateEntry(0.75m, null));

        Assert.Equal((decimal)expectedPaid, receipt.PaidAmount);
    }

    #endregion

    #region Recalculate

    [Fact]
    public async Task PaidBillCannotChangeRate()
    {
        var existing = ConvertedBill(paidAmount: 10m);
        var receipt = new Receipt { CurrencyId = (int)Currency.Cad, Amount = 75m };

        var error = await CreateManager().RecalculateReceiptCurrencyAsync(receipt, existing, refreshExchangeRate: true, requestedCurrencyId: null, default);

        Assert.Equal("This bill has a payment applied, so its exchange rate cannot be changed. Please edit the payment to match the bank instead.", error);
    }

    [Fact]
    public async Task PaidBillCannotChangeCurrency()
    {
        var existing = ConvertedBill(paidAmount: 10m);
        var receipt = new Receipt { CurrencyId = (int)Currency.Eur, Amount = 75m };

        var error = await CreateManager().RecalculateReceiptCurrencyAsync(receipt, existing, refreshExchangeRate: false, requestedCurrencyId: (int)Currency.Eur, default);

        Assert.Equal("This bill has a payment applied, so its currency cannot be changed.", error);
    }

    [Fact]
    public async Task EditInOwnCurrencyUsesSavedRate()
    {
        var existing = ConvertedBill(paidAmount: 0m);
        var receipt = new Receipt
        {
            CurrencyId = (int)Currency.Usd,
            Amount = 75m,
            ForeignAmount = 140m,
            Splits = new List<ReceiptSplit> { new() { ReceiptSplitId = 1, Amount = 45m, ForeignAmount = 60m }, new() { ReceiptSplitId = 2, Amount = 30m, ForeignAmount = 80m } }
        };

        var error = await CreateManager().RecalculateReceiptCurrencyAsync(receipt, existing, refreshExchangeRate: false, requestedCurrencyId: null, default);

        Assert.Null(error);
        Assert.Equal((int)Currency.Cad, receipt.CurrencyId);
        Assert.Equal(new[] { 45m, 60m }, receipt.Splits.Select(s => s.Amount).ToArray());
        Assert.Equal(105m, receipt.Amount);
        _exchangeRateService.Verify(s => s.GetRateToUsdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UsdBillSwitchedToForeignIsConverted()
    {
        var existing = new Receipt { CurrencyId = (int)Currency.Usd, Amount = 10m };
        var receipt = new Receipt { CurrencyId = (int)Currency.Cad, Amount = 10m };

        var error = await CreateManager().RecalculateReceiptCurrencyAsync(receipt, existing, refreshExchangeRate: false, requestedCurrencyId: null, new ReceiptRateEntry(2m, null));

        Assert.Null(error);
        Assert.Equal(20m, receipt.Amount);
        Assert.Equal(10m, receipt.ForeignAmount);
    }

    #endregion

    #region Private Helpers

    private static Receipt ConvertedBill(decimal paidAmount)
    {
        return new Receipt
        {
            CurrencyId = (int)Currency.Cad,
            ExchangeRate = 0.75m,
            Amount = 75m,
            ForeignAmount = 100m,
            PaidAmount = paidAmount,
            Splits = new List<ReceiptSplit> { new() { ReceiptSplitId = 1, Amount = 45m, ForeignAmount = 60m }, new() { ReceiptSplitId = 2, Amount = 30m, ForeignAmount = 40m } }
        };
    }

    private AccountingManager CreateManager()
    {
        return new AccountingManager(
            organizationRepository: null!,
            propertyRepository: null!,
            accountingRepository: null!,
            maintenanceRepository: null!,
            reservationRepository: null!,
            journalEntryRepository: null!,
            organizationManager: null!,
            contactRepository: null!,
            featureFlagService: null!,
            healthRepository: null!,
            exchangeRateService: _exchangeRateService.Object);
    }

    #endregion
}
