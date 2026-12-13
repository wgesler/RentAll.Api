using Moq;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;

namespace RentAll.Test;

/// <summary>
/// AccountingManager.RerateForeignBillsForPaymentAsync: the cases where a payment must NOT re-rate a foreign bill
/// (USD bill, partial payment, other payments already applied, exact amount). Nothing may be saved in these cases.
/// </summary>
public class AccountingManagerBillPaymentRerateTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid CurrentUser = Guid.NewGuid();
    private static readonly Guid BillId = Guid.NewGuid();
    private static readonly DateOnly PaymentDate = new(2026, 12, 10);

    private readonly Mock<IMaintenanceRepository> _maintenanceRepository = new();
    private readonly Mock<IAccountingRepository> _accountingRepository = new();
    private readonly Mock<IJournalEntryRepository> _journalEntryRepository = new();

    [Fact]
    public async Task UsdBillIsNotRerated()
    {
        await RunWithBill(new Receipt { ReceiptId = BillId, CurrencyId = (int)Currency.Usd, ExchangeRate = 1m, ForeignAmount = 100m, Amount = 100m }, paying: 98m);
    }

    [Fact]
    public async Task UnconvertedBillIsNotRerated()
    {
        await RunWithBill(new Receipt { ReceiptId = BillId, CurrencyId = (int)Currency.Cad, ExchangeRate = null, ForeignAmount = 100m, Amount = 75m }, paying: 74m);
    }

    [Fact]
    public async Task PartialPaymentIsNotRerated()
    {
        await RunWithBill(ForeignBill(paidAmount: 0m), paying: 40m);
    }

    [Fact]
    public async Task BillWithOtherPaymentsIsNotRerated()
    {
        await RunWithBill(ForeignBill(paidAmount: 20m), paying: 74m);
    }

    [Fact]
    public async Task ExactAmountIsNotRerated()
    {
        await RunWithBill(ForeignBill(paidAmount: 0m), paying: 75m);
    }

    [Fact]
    public async Task MissingBillIsSkipped()
    {
        var allocations = new List<PaymentBillAllocation> { new() { ReceiptId = BillId, Amount = 74m } };

        await CreateManager().RerateForeignBillsForPaymentAsync(allocations, null, PaymentDate, OrganizationId, CurrentUser);

        _maintenanceRepository.Verify(r => r.GetReceiptByIdAsync(BillId, OrganizationId), Times.Once);
        _maintenanceRepository.VerifyNoOtherCalls();
    }

    #region Private Helpers

    private static Receipt ForeignBill(decimal paidAmount)
    {
        return new Receipt { ReceiptId = BillId, OrganizationId = OrganizationId, CurrencyId = (int)Currency.Cad, ExchangeRate = 0.75m, ForeignAmount = 100m, Amount = 75m, PaidAmount = paidAmount };
    }

    private async Task RunWithBill(Receipt bill, decimal paying)
    {
        _maintenanceRepository.Setup(r => r.GetReceiptByIdAsync(BillId, OrganizationId)).ReturnsAsync(bill);
        var amountBefore = bill.Amount;
        var rateBefore = bill.ExchangeRate;
        var allocations = new List<PaymentBillAllocation> { new() { ReceiptId = BillId, Amount = paying } };

        await CreateManager().RerateForeignBillsForPaymentAsync(allocations, null, PaymentDate, OrganizationId, CurrentUser);

        Assert.Equal(amountBefore, bill.Amount);
        Assert.Equal(rateBefore, bill.ExchangeRate);
        _maintenanceRepository.Verify(r => r.GetReceiptByIdAsync(BillId, OrganizationId), Times.Once);
        _maintenanceRepository.VerifyNoOtherCalls();
        _accountingRepository.VerifyNoOtherCalls();
        _journalEntryRepository.VerifyNoOtherCalls();
    }

    private AccountingManager CreateManager()
    {
        return new AccountingManager(
            organizationRepository: null!,
            propertyRepository: null!,
            accountingRepository: _accountingRepository.Object,
            maintenanceRepository: _maintenanceRepository.Object,
            reservationRepository: null!,
            journalEntryRepository: _journalEntryRepository.Object,
            organizationManager: null!,
            contactRepository: null!,
            featureFlagService: null!,
            healthRepository: null!);
    }

    #endregion
}
