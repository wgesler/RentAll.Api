using System.Text.Json;
using Moq;
using S = RentAll.Test.TransferSplitReconciliationTestSupport;

namespace RentAll.Test;

/// <summary>
/// Read-once for transfers (AccountingManager.CheckTransferForSaveAsync): during the transfer pre-save check each deposit, journal line,
/// journal entry and office list is read from the database once; it is off again after the check, also when the check fails.
/// </summary>
public class TransferPrepareReadOnceTests
{
    private static readonly string[] ReadMethods =
    [
        "GetJournalEntryLineByIdAsync", "GetJournalEntryByIdAsync", "GetPaymentByIdAsync", "GetDepositByIdAsync",
        "GetDepositsByCriteriaAsync", "GetJournalEntriesAsync"
    ];

    public static TheoryData<string> ScenarioNames()
    {
        var data = new TheoryData<string>();
        foreach (var (name, _, _) in TransferPrepareTestSupport.Scenarios())
            data.Add(name);
        return data;
    }

    [Theory]
    [MemberData(nameof(ScenarioNames))]
    public async Task CreateTransfer_CheckReadsEachRecordOnce(string scenarioName)
    {
        var (name, build, paymentUnstamped) = TransferPrepareTestSupport.Scenarios().Single(scenario => scenario.Name == scenarioName);
        var (manager, accountingRepository, journalEntryRepository) = TransferPrepareTestSupport.CreateManager(paymentUnstamped);

        await TransferPrepareTestSupport.RunCreateAsync(manager, build());

        var repeated = accountingRepository.Invocations.Concat(journalEntryRepository.Invocations)
            .Where(invocation => ReadMethods.Contains(invocation.Method.Name))
            .GroupBy(invocation => invocation.Method.Name + "(" + string.Join(", ", invocation.Arguments.Select(DescribeArgument)) + ")")
            .Where(group => group.Count() > 1)
            .Select(group => $"{group.Key} x{group.Count()}")
            .ToList();
        Assert.Empty(repeated);
    }

    [Fact]
    public async Task ReadOnce_IsOffAfterTheTransferCheck()
    {
        var (manager, _, _) = TransferPrepareTestSupport.CreateManager();
        var result = await TransferPrepareTestSupport.RunCreateAsync(manager, S.BuildDp156TransferWithDistinctUfLineIds());

        Assert.StartsWith("ERROR InvalidOperationException: VALIDATION_PASSED", result);
        Assert.Null(DepositPrepareTestSupport.GetField(manager, "_prepareReadOnce"));
    }

    [Fact]
    public async Task ReadOnce_IsOffAfterTheTransferCheckFails_AndTheNextSaveGivesTheRecordedAnswer()
    {
        var (manager, accountingRepository, _) = TransferPrepareTestSupport.CreateManager();
        var deposits = await accountingRepository.Object.GetDepositsByCriteriaAsync(new Domain.Models.DepositGetCriteria());
        accountingRepository
            .Setup(repo => repo.GetDepositsByCriteriaAsync(It.IsAny<Domain.Models.DepositGetCriteria>()))
            .ThrowsAsync(new TimeoutException("database timeout"));

        var failed = await TransferPrepareTestSupport.RunCreateAsync(manager, S.BuildDp156TransferWithDistinctUfLineIds());
        Assert.StartsWith("ERROR TimeoutException: database timeout", failed);
        Assert.Null(DepositPrepareTestSupport.GetField(manager, "_prepareReadOnce"));

        // The failed read is not remembered: once the database answers again, the same manager gives the recorded answer.
        accountingRepository
            .Setup(repo => repo.GetDepositsByCriteriaAsync(It.IsAny<Domain.Models.DepositGetCriteria>()))
            .ReturnsAsync(deposits);
        var name = "DP156 transfer, distinct UF lines (what the screen sends)";
        var recorded = TransferPrepareSnapshotExpected.Recording.Replace("\r\n", "\n").Split('\n')
            .Single(line => line.StartsWith(name + " => ", StringComparison.Ordinal));
        var again = await TransferPrepareTestSupport.RunCreateAsync(manager, S.BuildDp156TransferWithDistinctUfLineIds());
        Assert.Equal(recorded, name + " => " + again);
    }

    private static string DescribeArgument(object? argument)
        => argument is null ? "null"
            : argument is Guid or string or int or bool ? argument.ToString()!
            : JsonSerializer.Serialize(argument);
}
