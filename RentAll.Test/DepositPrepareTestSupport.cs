using System.Reflection;
using System.Text.Json;
using Moq;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;
using S = RentAll.Test.TransferSplitReconciliationTestSupport;

namespace RentAll.Test;

/// <summary>
/// Runs the deposit pre-save check (AccountingManager.PrepareDepositForSaveAsync) on fixed deposit scenarios built on the
/// DP-156 / PY-953 / R-000000093-005 fixture, and records exactly what it decides (every deposit and split field, or the error).
/// The recording is compared against one taken from the code before read-once was added, so the check must give identical answers.
/// </summary>
internal static class DepositPrepareTestSupport
{
    internal static readonly Guid NewDepositId = Guid.Parse("0000000d-0000-0000-0000-000000000001");
    internal static readonly Guid DeadLineId = Guid.Parse("0000000e-0000-0000-0000-00000000dead");

    /// <summary>Each scenario: a deposit to check. The office's existing deposits are DP-156 (from the fixture).</summary>
    internal static IReadOnlyList<(string Name, Func<Deposit> Build)> Scenarios() =>
    [
        ("DP156 as saved (splits on AR lines)", () => Deposit156()),
        ("DP156 splits on UF lines (what the screen sends)", () => WithLines(Deposit156(), S.Payment953UfLineId, S.R093UfLineId)),
        ("DP156 splits with no line (office rematch)", () => WithLines(Deposit156(), null, null)),
        ("DP156 one dead line, one UF line", () => WithLines(Deposit156(), DeadLineId, S.R093UfLineId)),
        ("New deposit on UF lines (create)", () => AsNewDeposit(WithLines(Deposit156(), S.Payment953UfLineId, S.R093UfLineId))),
        ("New deposit with no lines (create, office rematch)", () => AsNewDeposit(WithLines(Deposit156(), null, null))),
        ("New deposit on AR lines already claimed by DP156", () => AsNewDeposit(Deposit156())),
        ("Deposit dated before the payment", () => WithDate(Deposit156(), new DateOnly(2026, 9, 9))),
        ("New deposit dated before the payment, on UF lines", () => WithDate(AsNewDeposit(WithLines(Deposit156(), S.Payment953UfLineId, S.R093UfLineId)), new DateOnly(2026, 9, 9))),
        ("Deposit with no splits", () => { var d = Deposit156(); d.Splits = []; return d; }),
        ("One split only, on the PY-953 UF line", () => { var d = WithLines(Deposit156(), S.Payment953UfLineId, null); d.Splits = [d.Splits![0]]; d.Amount = 4060m; return d; }),
    ];

    internal static Deposit Deposit156() => Invoke<Deposit>("BuildDeposit156");

    internal static Payment Payment953() => Invoke<List<Payment>>("BuildPayments").Single();

    internal static Deposit WithLines(Deposit deposit, Guid? first, Guid? second)
    {
        deposit.Splits![0].JournalEntryLineId = first;
        deposit.Splits![1].JournalEntryLineId = second;
        return deposit;
    }

    internal static Deposit AsNewDeposit(Deposit deposit)
    {
        deposit.DepositId = NewDepositId;
        deposit.DepositCode = "DP-000000999";
        return deposit;
    }

    internal static Deposit WithDate(Deposit deposit, DateOnly date)
    {
        deposit.DepositDate = date;
        return deposit;
    }

    /// <summary>A fresh manager on the fixture's mocks (strict: an unexpected repository call fails the same way in every build).</summary>
    internal static (AccountingManager Manager, Mock<IAccountingRepository> AccountingRepository, Mock<IJournalEntryRepository> JournalEntryRepository) CreateManager()
    {
        var manager = S.CreateManager(out var accountingRepository);
        var journalEntryRepository = Mock.Get((IJournalEntryRepository)GetField(manager, "_journalEntryRepository")!);
        FillDepositCheckReads(accountingRepository, journalEntryRepository);
        return (manager, accountingRepository, journalEntryRepository);
    }

    /// <summary>The transfer fixture has no answer for some reads only the deposit check makes; answer them from the same fixture.</summary>
    private static void FillDepositCheckReads(Mock<IAccountingRepository> accountingRepository, Mock<IJournalEntryRepository> journalEntryRepository)
    {
        var invoicePayments = Invoke<List<Payment>>("BuildPayments");
        accountingRepository
            .Setup(repo => repo.GetPaymentsByOfficeIdsAsync(S.OrganizationId, S.OfficeId.ToString(), It.IsAny<int>()))
            .ReturnsAsync((Guid _, string _, int kind) => kind == (int)Domain.Enums.PaymentKind.Invoice ? invoicePayments : []);
        // The database's exact AR rematch for DP-156: split 1 is the PY-953 AR line; split 2 has no exact match.
        accountingRepository
            .Setup(repo => repo.GetDepositSplitArRematchCandidatesAsync(S.OrganizationId, S.Deposit156Id))
            .ReturnsAsync(new DepositSplitArRematchCandidates
            {
                ExactMatches = [new DepositSplitArRematchMatch { DepositSplitId = 1, PaymentId = S.Payment953Id, ArJournalEntryLineId = S.Payment953ArLineId, PaymentCode = "PY-000000953", MatchOutcome = "Exact match" }]
            });
        // A new deposit is not in the database yet.
        accountingRepository
            .Setup(repo => repo.GetDepositByIdAsync(NewDepositId, S.OrganizationId))
            .ReturnsAsync((Deposit?)null);
        // A line id the fixture does not know is a deleted line: the repository returns nothing for it.
        journalEntryRepository
            .Setup(repo => repo.GetJournalEntryLineByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Guid lineId) => lineId == DeadLineId ? null : Invoke<JournalEntryLine>("BuildLineById", lineId));
    }

    internal static async Task<string> RunPrepareAsync(AccountingManager manager, Deposit deposit)
    {
        var method = typeof(AccountingManager).GetMethod("PrepareDepositForSaveAsync", BindingFlags.Instance | BindingFlags.NonPublic, [typeof(Deposit)])
            ?? throw new InvalidOperationException("PrepareDepositForSaveAsync not found");
        try
        {
            await (Task)method.Invoke(manager, [deposit])!;
            return "OK " + JsonSerializer.Serialize(deposit);
        }
        catch (Exception ex)
        {
            return $"ERROR {ex.GetType().Name}: {ex.Message} | deposit after: {JsonSerializer.Serialize(deposit)}";
        }
    }

    /// <summary>Records every scenario, in order, one line each.</summary>
    internal static async Task<string> RecordAllAsync()
    {
        var lines = new List<string>();
        foreach (var (name, build) in Scenarios())
        {
            var (manager, _, _) = CreateManager();
            lines.Add($"{name} => {await RunPrepareAsync(manager, build())}");
        }
        return string.Join("\n", lines);
    }

    internal static object? GetField(object target, string name)
        => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(target);

    /// <summary>Calls one of the fixture's private builders; parameters not given take their defaults.</summary>
    private static T Invoke<T>(string name, params object?[] args)
    {
        var method = typeof(S).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)!;
        var parameters = method.GetParameters();
        var values = parameters.Select((parameter, index) => index < args.Length ? args[index] : parameter.DefaultValue).ToArray();
        return (T)method.Invoke(null, values)!;
    }
}
