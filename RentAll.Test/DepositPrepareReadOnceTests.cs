using System.Reflection;
using System.Runtime.CompilerServices;
using Moq;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;
using S = RentAll.Test.TransferSplitReconciliationTestSupport;

namespace RentAll.Test;

/// <summary>
/// Read-once (AccountingManager.PrepareReadOnce.cs): during the deposit pre-save check each journal line, journal entry and payment
/// is read from the database once; it is off again after the check (also when the check fails) and never on during a health check.
/// </summary>
public class DepositPrepareReadOnceTests
{
    private static readonly string[] ReadMethods = ["GetJournalEntryLineByIdAsync", "GetJournalEntryByIdAsync", "GetPaymentByIdAsync", "GetJournalEntriesByPaymentIdAsync"];

    public static TheoryData<string> ScenarioNames()
    {
        var data = new TheoryData<string>();
        foreach (var (name, _) in DepositPrepareTestSupport.Scenarios())
            data.Add(name);
        return data;
    }

    [Theory]
    [MemberData(nameof(ScenarioNames))]
    public async Task PrepareDepositForSave_ReadsEachRecordOnce(string scenarioName)
    {
        var (manager, accountingRepository, journalEntryRepository) = DepositPrepareTestSupport.CreateManager();
        var deposit = DepositPrepareTestSupport.Scenarios().Single(scenario => scenario.Name == scenarioName).Build();

        await DepositPrepareTestSupport.RunPrepareAsync(manager, deposit);

        var repeated = accountingRepository.Invocations.Concat(journalEntryRepository.Invocations)
            .Where(invocation => ReadMethods.Contains(invocation.Method.Name))
            .GroupBy(invocation => invocation.Method.Name + "(" + string.Join(", ", invocation.Arguments.Select(DescribeArgument)) + ")")
            .Where(group => group.Count() > 1)
            .Select(group => $"{group.Key} x{group.Count()}")
            .ToList();
        Assert.Empty(repeated);
    }

    [Fact]
    public async Task ReadOnce_IsOffAfterTheCheck_SoLaterReadsGoToTheDatabase()
    {
        var (manager, _, journalEntryRepository) = DepositPrepareTestSupport.CreateManager();
        await DepositPrepareTestSupport.RunPrepareAsync(manager, DepositPrepareTestSupport.WithLines(DepositPrepareTestSupport.Deposit156(), S.Payment953UfLineId, S.R093UfLineId));

        Assert.Null(DepositPrepareTestSupport.GetField(manager, "_prepareReadOnce"));

        journalEntryRepository.Invocations.Clear();
        await ReadJournalEntryLineAsync(manager, S.Payment953UfLineId);
        await ReadJournalEntryLineAsync(manager, S.Payment953UfLineId);
        Assert.Equal(2, journalEntryRepository.Invocations.Count(invocation => invocation.Method.Name == "GetJournalEntryLineByIdAsync"));
    }

    [Fact]
    public async Task ReadOnce_IsOffAfterTheCheckFails_AndTheNextCheckGivesTheRecordedAnswer()
    {
        var (manager, accountingRepository, _) = DepositPrepareTestSupport.CreateManager();
        accountingRepository
            .Setup(repo => repo.GetPaymentByIdAsync(S.Payment953Id, S.OrganizationId))
            .ThrowsAsync(new TimeoutException("database timeout"));

        var failed = await DepositPrepareTestSupport.RunPrepareAsync(manager, DepositPrepareTestSupport.WithLines(DepositPrepareTestSupport.Deposit156(), S.Payment953UfLineId, S.R093UfLineId));
        Assert.StartsWith("ERROR TimeoutException: database timeout", failed);
        Assert.Null(DepositPrepareTestSupport.GetField(manager, "_prepareReadOnce"));

        // The failed read is not remembered: once the database answers again, the same manager gives the recorded answer.
        var payment = DepositPrepareTestSupport.Payment953();
        accountingRepository
            .Setup(repo => repo.GetPaymentByIdAsync(S.Payment953Id, S.OrganizationId))
            .ReturnsAsync(payment);
        var recorded = DepositPrepareSnapshotExpected.Recording.Replace("\r\n", "\n").Split('\n')
            .Single(line => line.StartsWith("DP156 splits on UF lines (what the screen sends) => ", StringComparison.Ordinal));
        var again = await DepositPrepareTestSupport.RunPrepareAsync(manager, DepositPrepareTestSupport.WithLines(DepositPrepareTestSupport.Deposit156(), S.Payment953UfLineId, S.R093UfLineId));
        Assert.Equal(recorded, "DP156 splits on UF lines (what the screen sends) => " + again);
    }

    [Fact]
    public void ReadOnce_NeverStartsDuringAHealthCheck()
    {
        var (manager, _, _) = DepositPrepareTestSupport.CreateManager();
        var officeSyncCacheField = typeof(AccountingManager).GetField("_officeSyncCache", BindingFlags.Instance | BindingFlags.NonPublic)!;
        officeSyncCacheField.SetValue(manager, RuntimeHelpers.GetUninitializedObject(officeSyncCacheField.FieldType));

        var started = (bool)typeof(AccountingManager).GetMethod("BeginPrepareReadOnce", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(manager, null)!;

        Assert.False(started);
        Assert.Null(DepositPrepareTestSupport.GetField(manager, "_prepareReadOnce"));
    }

    private static Task<JournalEntryLine?> ReadJournalEntryLineAsync(AccountingManager manager, Guid lineId)
        => (Task<JournalEntryLine?>)typeof(AccountingManager).GetMethod("ReadJournalEntryLineByIdAsync", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(manager, [lineId])!;

    private static string DescribeArgument(object? argument)
        => argument is JournalEntryGetByPaymentIdCriteria criteria ? $"{criteria.OrganizationId}/{criteria.PaymentId}" : argument?.ToString() ?? "null";
}
