using Moq;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;

namespace RentAll.Test;

/// <summary>
/// AccountingManager invoice currency: a new invoice on a foreign-currency reservation, and editing a converted invoice.
/// </summary>
public class AccountingManagerInvoiceCurrencyTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid ReservationId = Guid.NewGuid();

    private readonly Mock<IReservationRepository> _reservationRepository = new();
    private readonly Mock<IExchangeRateService> _exchangeRateService = new();

    public AccountingManagerInvoiceCurrencyTests()
    {
        _exchangeRateService.Setup(s => s.GetRateToUsdAsync("CAD", It.IsAny<CancellationToken>())).ReturnsAsync(new ExchangeRateQuote { Rate = 0.7m, RateDate = new DateOnly(2026, 12, 1) });
    }

    #region Convert

    [Fact]
    public async Task InvoiceWithoutReservationStaysUsd()
    {
        var invoice = new Invoice { OrganizationId = OrganizationId, CurrencyId = (int)Currency.Cad, ReservationId = null };

        var error = await CreateManager().ConvertInvoiceToUsdAsync(invoice);

        Assert.Null(error);
        Assert.Equal((int)Currency.Usd, invoice.CurrencyId);
        Assert.Null(invoice.ExchangeRate);
    }

    [Fact]
    public async Task UsdReservationIsNotConverted()
    {
        SetupReservation(Currency.Usd);
        var invoice = NewInvoice(totalAmount: 120m);

        var error = await CreateManager().ConvertInvoiceToUsdAsync(invoice);

        Assert.Null(error);
        Assert.Equal(100m, invoice.LedgerLines[0].Amount);
        _exchangeRateService.Verify(s => s.GetRateToUsdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ForeignReservationConvertsLinesAndKeepsOriginals()
    {
        SetupReservation(Currency.Cad);
        var invoice = NewInvoice(totalAmount: 120m);

        var error = await CreateManager().ConvertInvoiceToUsdAsync(invoice);

        Assert.Null(error);
        Assert.Equal((int)Currency.Cad, invoice.CurrencyId);
        Assert.Equal(0.7m, invoice.ExchangeRate);
        Assert.Equal(new[] { 70m, 14m }, invoice.LedgerLines.Select(l => l.Amount).ToArray());
        Assert.Equal(new decimal?[] { 100m, 20m }, invoice.LedgerLines.Select(l => l.ForeignAmount).ToArray());
        Assert.Equal(35m, invoice.LedgerLines[0].Rate);
        Assert.Equal(50m, invoice.LedgerLines[0].ForeignRate);
        Assert.Equal(84m, invoice.TotalAmount);
    }

    [Fact]
    public async Task TotalThatDoesNotMatchLinesIsConvertedOnItsOwn()
    {
        SetupReservation(Currency.Cad);
        var invoice = NewInvoice(totalAmount: 130m);

        await CreateManager().ConvertInvoiceToUsdAsync(invoice);

        Assert.Equal(91m, invoice.TotalAmount);
    }

    [Fact]
    public async Task AmountsAlreadyInUsdOnlyGetOriginals()
    {
        SetupReservation(Currency.Cad);
        var invoice = NewInvoice(totalAmount: 120m);
        invoice.LedgerLines[0].Amount = 70m;

        await CreateManager().ConvertInvoiceToUsdAsync(invoice, amountsInUsd: true);

        Assert.Equal(70m, invoice.LedgerLines[0].Amount);
        Assert.Equal(100m, invoice.LedgerLines[0].ForeignAmount);
    }

    [Fact]
    public async Task RateServiceFailureIsReported()
    {
        SetupReservation(Currency.Cad);
        _exchangeRateService.Setup(s => s.GetRateToUsdAsync("CAD", It.IsAny<CancellationToken>())).ThrowsAsync(new Exception("down"));

        var error = await CreateManager().ConvertInvoiceToUsdAsync(NewInvoice(totalAmount: 120m));

        Assert.Equal("The invoice was not saved because the CAD to USD exchange rate could not be loaded. Please try again later, or contact your administrator.", error);
    }

    #endregion

    #region Recalculate

    [Fact]
    public async Task PaidInvoiceCannotRefreshRate()
    {
        var existing = new Invoice { CurrencyId = (int)Currency.Cad, ExchangeRate = 0.5m, PaidAmount = 10m };

        var error = await CreateManager().RecalculateConvertedInvoiceAsync(new Invoice(), existing, refreshExchangeRate: true);

        Assert.Equal("This invoice has a payment applied, so its exchange rate cannot be changed.", error);
    }

    [Fact]
    public async Task EditAtSavedRateKeepsOriginalsAndConvertsNewLines()
    {
        var lineId = Guid.NewGuid();
        var existing = new Invoice { CurrencyId = (int)Currency.Cad, ExchangeRate = 0.5m, LedgerLines = new List<LedgerLine> { new() { LedgerLineId = lineId, Amount = 50m, ForeignAmount = 100m } } };
        var invoice = new Invoice
        {
            TotalAmount = 50m,
            LedgerLines = new List<LedgerLine> { new() { LedgerLineId = lineId, Amount = 50m }, new() { LedgerLineId = Guid.Empty, Amount = 0m, ForeignAmount = 30m } }
        };

        var error = await CreateManager().RecalculateConvertedInvoiceAsync(invoice, existing, refreshExchangeRate: false);

        Assert.Null(error);
        Assert.Equal(100m, invoice.LedgerLines[0].ForeignAmount);
        Assert.Equal(new[] { 50m, 15m }, invoice.LedgerLines.Select(l => l.Amount).ToArray());
        Assert.Equal(65m, invoice.TotalAmount);
        Assert.Equal((int)Currency.Cad, invoice.CurrencyId);
    }

    [Fact]
    public async Task UnconvertedInvoiceIsLeftAlone()
    {
        var invoice = new Invoice { TotalAmount = 10m };

        var error = await CreateManager().RecalculateConvertedInvoiceAsync(invoice, new Invoice { ExchangeRate = null }, refreshExchangeRate: true);

        Assert.Null(error);
        Assert.Equal(10m, invoice.TotalAmount);
    }

    #endregion

    #region Private Helpers

    private void SetupReservation(Currency currency)
    {
        _reservationRepository.Setup(r => r.GetReservationByIdAsync(ReservationId, OrganizationId)).ReturnsAsync(new Reservation { ReservationId = ReservationId, OrganizationId = OrganizationId, Currency = currency });
    }

    private static Invoice NewInvoice(decimal totalAmount)
    {
        return new Invoice
        {
            OrganizationId = OrganizationId,
            ReservationId = ReservationId,
            TotalAmount = totalAmount,
            LedgerLines = new List<LedgerLine> { new() { Amount = 100m, Rate = 50m }, new() { Amount = 20m } }
        };
    }

    private AccountingManager CreateManager()
    {
        return new AccountingManager(
            organizationRepository: null!,
            propertyRepository: null!,
            accountingRepository: null!,
            maintenanceRepository: null!,
            reservationRepository: _reservationRepository.Object,
            journalEntryRepository: null!,
            organizationManager: null!,
            contactRepository: null!,
            featureFlagService: null!,
            healthRepository: null!,
            exchangeRateService: _exchangeRateService.Object);
    }

    #endregion
}
