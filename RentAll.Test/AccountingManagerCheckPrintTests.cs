using Moq;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;

namespace RentAll.Test;

/// <summary>
/// AccountingManager.AssignCheckNumbersAsync (check printing), moved out of AccountingController.
/// </summary>
public class AccountingManagerCheckPrintTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid CurrentUser = Guid.NewGuid();
    private const int OfficeId = 3;

    private readonly Mock<IOrganizationRepository> _organizationRepository = new();
    private readonly Mock<IAccountingRepository> _accountingRepository = new();
    private readonly Mock<IJournalEntryRepository> _journalEntryRepository = new();

    public AccountingManagerCheckPrintTests()
    {
        _organizationRepository.Setup(r => r.GetAccountingOfficeByIdAsync(OrganizationId, OfficeId)).ReturnsAsync(new AccountingOffice { OrganizationId = OrganizationId, OfficeId = OfficeId });
    }

    [Fact]
    public async Task AssignsNumbersInOrderAndSavesNextOnAccountingOffice()
    {
        var first = AddJournalEntry();
        var second = AddJournalEntry();

        var result = await CreateManager().AssignCheckNumbersAsync(OrganizationId, OfficeId, null, 101, new[] { first, second, first }, CurrentUser);

        Assert.Null(result.ErrorMessage);
        Assert.Equal(103, result.NextCheckNumber);
        Assert.Equal(new[] { (first, "101"), (second, "102") }, result.Assignments.Select(a => (a.JournalEntryId, a.CheckNumber)).ToArray());
        _journalEntryRepository.Verify(r => r.UpdateJournalEntryCheckNumberByIdAsync(first, OrganizationId, "101", CurrentUser), Times.Once);
        _journalEntryRepository.Verify(r => r.UpdateJournalEntryCheckNumberByIdAsync(second, OrganizationId, "102", CurrentUser), Times.Once);
        _organizationRepository.Verify(r => r.UpdateAccountingOfficeCheckNumberByIdAsync(OrganizationId, OfficeId, 103, CurrentUser), Times.Once);
        _accountingRepository.Verify(r => r.UpdateBankAccountByIdAsync(It.IsAny<BankAccount>()), Times.Never);
    }

    [Fact]
    public async Task SavesNextNumberOnBankAccountWhenOneIsGiven()
    {
        var journalEntryId = AddJournalEntry();
        var bank = new BankAccount { BankAccountId = 7, OrganizationId = OrganizationId, OfficeId = OfficeId, CurrentCheckNumber = 1 };
        _accountingRepository.Setup(r => r.GetBankAccountByIdAsync(7, OrganizationId, OfficeId)).ReturnsAsync(bank);

        var result = await CreateManager().AssignCheckNumbersAsync(OrganizationId, OfficeId, 7, 500, new[] { journalEntryId }, CurrentUser);

        Assert.Null(result.ErrorMessage);
        Assert.Equal(501, result.NextCheckNumber);
        Assert.Equal(501, bank.CurrentCheckNumber);
        Assert.Equal(CurrentUser, bank.ModifiedBy);
        _accountingRepository.Verify(r => r.UpdateBankAccountByIdAsync(bank), Times.Once);
        _organizationRepository.Verify(r => r.UpdateAccountingOfficeCheckNumberByIdAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task MissingAccountingOfficeIsNotFoundAndNumbersNothing()
    {
        var journalEntryId = AddJournalEntry();

        var result = await CreateManager().AssignCheckNumbersAsync(OrganizationId, 99, null, 1, new[] { journalEntryId }, CurrentUser);

        Assert.True(result.IsNotFound);
        Assert.Equal("Accounting office not found", result.ErrorMessage);
        _journalEntryRepository.Verify(r => r.UpdateJournalEntryCheckNumberByIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task MissingBankIsNotFoundAfterNumbering()
    {
        var journalEntryId = AddJournalEntry();

        var result = await CreateManager().AssignCheckNumbersAsync(OrganizationId, OfficeId, 7, 10, new[] { journalEntryId }, CurrentUser);

        Assert.True(result.IsNotFound);
        Assert.Equal("Bank not found", result.ErrorMessage);
        _journalEntryRepository.Verify(r => r.UpdateJournalEntryCheckNumberByIdAsync(journalEntryId, OrganizationId, "10", CurrentUser), Times.Once);
    }

    [Fact]
    public async Task StopsAtJournalEntryThatAlreadyHasCheckNumber()
    {
        var first = AddJournalEntry();
        var numbered = AddJournalEntry(checkNumber: "77");
        var third = AddJournalEntry();

        var result = await CreateManager().AssignCheckNumbersAsync(OrganizationId, OfficeId, null, 1, new[] { first, numbered, third }, CurrentUser);

        Assert.False(result.IsNotFound);
        Assert.Equal($"Journal entry {numbered} already has check number 77", result.ErrorMessage);
        _journalEntryRepository.Verify(r => r.UpdateJournalEntryCheckNumberByIdAsync(first, OrganizationId, "1", CurrentUser), Times.Once);
        _journalEntryRepository.Verify(r => r.UpdateJournalEntryCheckNumberByIdAsync(third, It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid>()), Times.Never);
        _organizationRepository.Verify(r => r.UpdateAccountingOfficeCheckNumberByIdAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task RefusesJournalEntryFromAnotherOffice()
    {
        var other = AddJournalEntry(officeId: 4);

        var result = await CreateManager().AssignCheckNumbersAsync(OrganizationId, OfficeId, null, 1, new[] { other }, CurrentUser);

        Assert.Equal($"Journal entry {other} does not belong to office {OfficeId}", result.ErrorMessage);
        Assert.False(result.IsNotFound);
    }

    [Fact]
    public async Task RefusesMissingJournalEntry()
    {
        var missing = Guid.NewGuid();

        var result = await CreateManager().AssignCheckNumbersAsync(OrganizationId, OfficeId, null, 1, new[] { missing }, CurrentUser);

        Assert.Equal($"Journal entry not found: {missing}", result.ErrorMessage);
        Assert.False(result.IsNotFound);
    }

    #region Private Helpers

    private Guid AddJournalEntry(int officeId = OfficeId, string? checkNumber = null)
    {
        var id = Guid.NewGuid();
        _journalEntryRepository.Setup(r => r.GetJournalEntryByIdAsync(id, OrganizationId)).ReturnsAsync(new JournalEntry { JournalEntryId = id, OrganizationId = OrganizationId, OfficeId = officeId, CheckNumber = checkNumber });
        return id;
    }

    private AccountingManager CreateManager()
    {
        return new AccountingManager(
            organizationRepository: _organizationRepository.Object,
            propertyRepository: null!,
            accountingRepository: _accountingRepository.Object,
            maintenanceRepository: null!,
            reservationRepository: null!,
            journalEntryRepository: _journalEntryRepository.Object,
            organizationManager: null!,
            contactRepository: null!,
            featureFlagService: null!,
            healthRepository: null!);
    }

    #endregion
}
