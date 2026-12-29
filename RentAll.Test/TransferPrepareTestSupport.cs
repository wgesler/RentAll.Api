using System.Reflection;
using System.Text.Json;
using Moq;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;
using S = RentAll.Test.TransferSplitReconciliationTestSupport;

namespace RentAll.Test;

/// <summary>
/// Runs a transfer save (AccountingManager.CreateTransferAsync) up to the insert on fixed transfer scenarios built on the
/// DP-156 / PY-953 / R-000000093-005 fixture. The fixture's insert throws VALIDATION_PASSED, so everything before it runs:
/// the transfer pre-save check (PrepareTransferForSaveAsync) and the unresolved-line check (GetUnresolvedTransferSplitMessagesAsync).
/// The test records exactly what they decide (every transfer and split field, or the error) and compares it with a recording
/// taken from the code before read-once covered transfers, so the check must give identical answers.
/// </summary>
internal static class TransferPrepareTestSupport
{
    internal static readonly Guid DeadLineId = Guid.Parse("0000000e-0000-0000-0000-00000000dead");

    /// <summary>Each scenario: a transfer to save, and whether PY-953 is still unstamped (not yet on DP-156).</summary>
    internal static IReadOnlyList<(string Name, Func<Transfer> Build, bool PaymentUnstamped)> Scenarios() =>
    [
        ("DP156 transfer, PY953 and R093 splits (fixture)", () => S.BuildDp156TransferWithPy953AndR093Splits(), false),
        ("DP156 transfer, distinct UF lines (what the screen sends)", () => S.BuildDp156TransferWithDistinctUfLineIds(), false),
        ("Splits with no line (rematch)", () => WithLines(S.BuildDp156TransferWithDistinctUfLineIds(), null, null), false),
        ("Both splits on the shared escrow line", () => WithLines(S.BuildDp156TransferWithDistinctUfLineIds(), S.EscrowLineId, S.EscrowLineId), false),
        ("One dead line, one UF line", () => WithLines(S.BuildDp156TransferWithDistinctUfLineIds(), DeadLineId, S.Payment953UfLineId), false),
        ("Splits on the AR lines", () => WithLines(S.BuildDp156TransferWithDistinctUfLineIds(), S.R093ArLineId, S.Payment953ArLineId), false),
        ("R093 amount off by 50", () => { var t = S.BuildDp156TransferWithDistinctUfLineIds(); t.Splits![0].Amount = 7700m; t.Amount = 11760m; return t; }, false),
        ("R093 split only", () => { var t = S.BuildDp156TransferWithDistinctUfLineIds(); t.Splits = [t.Splits![0]]; t.Amount = 7750m; return t; }, false),
        ("PY953 split only, no line", () => { var t = WithLines(S.BuildDp156TransferWithDistinctUfLineIds(), null, null); t.Splits = [t.Splits![1]]; t.Amount = 4060m; return t; }, false),
        ("Transfer dated before the deposit", () => { var t = S.BuildDp156TransferWithDistinctUfLineIds(); t.TransferDate = new DateOnly(2026, 9, 10); return t; }, false),
        ("No splits", () => { var t = S.BuildDp156TransferWithDistinctUfLineIds(); t.Splits = []; return t; }, false),
        ("PY953 not stamped on DP156, distinct UF lines", () => S.BuildDp156TransferWithDistinctUfLineIds(), true),
        ("PY953 not stamped on DP156, no lines", () => WithLines(S.BuildDp156TransferWithDistinctUfLineIds(), null, null), true),
    ];

    internal static Transfer WithLines(Transfer transfer, Guid? first, Guid? second)
    {
        transfer.Splits![0].JournalEntryLineId = first;
        transfer.Splits![1].JournalEntryLineId = second;
        return transfer;
    }

    /// <summary>A fresh manager on the fixture's strict mocks: an unexpected repository call fails the same way in every build.</summary>
    internal static (AccountingManager Manager, Mock<IAccountingRepository> AccountingRepository, Mock<IJournalEntryRepository> JournalEntryRepository) CreateManager(bool paymentUnstamped = false)
    {
        var manager = S.CreateManager(out var accountingRepository);
        var journalEntryRepository = Mock.Get((IJournalEntryRepository)DepositPrepareTestSupport.GetField(manager, "_journalEntryRepository")!);
        // A line id the fixture does not know is a deleted line: the repository returns nothing for it.
        journalEntryRepository
            .Setup(repo => repo.GetJournalEntryLineByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Guid lineId) => lineId == DeadLineId ? null : Invoke<JournalEntryLine>("BuildLineById", lineId));
        if (paymentUnstamped)
        {
            var payments = Invoke<List<Payment>>("BuildPayments", false);
            accountingRepository.Setup(repo => repo.GetPaymentByIdAsync(S.Payment953Id, S.OrganizationId)).ReturnsAsync(payments[0]);
            accountingRepository
                .Setup(repo => repo.GetPaymentsByOfficeIdsAsync(S.OrganizationId, S.OfficeId.ToString(), (int)Domain.Enums.PaymentKind.Invoice))
                .ReturnsAsync(payments);
        }
        return (manager, accountingRepository, journalEntryRepository);
    }

    internal static async Task<string> RunCreateAsync(AccountingManager manager, Transfer transfer)
    {
        try
        {
            await manager.CreateTransferAsync(transfer, S.CurrentUser);
            return "OK " + JsonSerializer.Serialize(transfer);
        }
        catch (Exception ex)
        {
            return $"ERROR {ex.GetType().Name}: {ex.Message} | transfer after: {JsonSerializer.Serialize(transfer)}";
        }
    }

    /// <summary>Records every scenario, in order, one line each.</summary>
    internal static async Task<string> RecordAllAsync()
    {
        var lines = new List<string>();
        foreach (var (name, build, paymentUnstamped) in Scenarios())
        {
            var (manager, _, _) = CreateManager(paymentUnstamped);
            lines.Add($"{name} => {await RunCreateAsync(manager, build())}");
        }
        return string.Join("\n", lines);
    }

    /// <summary>Calls one of the fixture's private builders; parameters not given take their defaults.</summary>
    private static T Invoke<T>(string name, params object?[] args)
    {
        var method = typeof(S).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)!;
        var parameters = method.GetParameters();
        var values = parameters.Select((parameter, index) => index < args.Length ? args[index] : parameter.DefaultValue).ToArray();
        return (T)method.Invoke(null, values)!;
    }
}
