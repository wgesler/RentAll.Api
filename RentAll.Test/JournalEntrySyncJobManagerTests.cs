using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;

namespace RentAll.Test;

/// <summary>
/// JournalEntrySyncJobManager: the Health screen's background journal-entry jobs (start, run in their own scope, status)
/// and the owner AP soft close after an owner statement month close.
/// </summary>
public class JournalEntrySyncJobManagerTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid CurrentUser = Guid.NewGuid();
    private const string OfficeIds = "1,2";

    private readonly Mock<IAccountingManager> _accountingManager = new();
    private readonly Mock<IServiceScope> _scope = new();
    private readonly Mock<IServiceScopeFactory> _scopeFactory = new();

    public JournalEntrySyncJobManagerTests()
    {
        var provider = new Mock<IServiceProvider>();
        provider.Setup(p => p.GetService(typeof(IAccountingManager))).Returns(_accountingManager.Object);
        _scope.Setup(s => s.ServiceProvider).Returns(provider.Object);
        _scopeFactory.Setup(f => f.CreateScope()).Returns(_scope.Object);
    }

    [Theory]
    [InlineData("invoice", true)]
    [InlineData("Payment", true)]
    [InlineData("workorder", true)]
    [InlineData("transfer", true)]
    [InlineData("departureFee", false)]
    [InlineData("bogus", false)]
    [InlineData(null, false)]
    public void IsDocumentTypeSyncSupported(string? syncType, bool expected)
    {
        Assert.Equal(expected, CreateManager().IsDocumentTypeSyncSupported(syncType));
    }

    [Fact]
    public void UnknownJobHasNoStatus()
    {
        Assert.Null(CreateManager().GetJobStatus("no-such-job"));
    }

    [Fact]
    public async Task InvoiceSyncRunsInItsOwnScopeAndCompletes()
    {
        var manager = CreateManager();

        var jobId = manager.StartDocumentTypeSync(OrganizationId, OfficeIds, CurrentUser, "Invoice", null, null, healthFix: false);
        var status = await WaitForCompletionAsync(manager, jobId);

        Assert.False(status.IsRunning);
        Assert.Equal("Sync complete.", status.Message);
        var type = Assert.Single(status.Types);
        Assert.Equal("invoice", type.Type);
        Assert.Equal("Invoices", type.Label);
        _accountingManager.Verify(m => m.SyncInvoiceJournalEntriesAsync(OrganizationId, OfficeIds, CurrentUser, It.IsAny<IProgress<JournalEntrySyncProgress>?>()), Times.Once);
        _scope.Verify(s => s.Dispose(), Times.Once);
    }

    [Fact]
    public async Task PaymentSyncLinksDocumentsAtEndButTransferDoesNot()
    {
        var manager = CreateManager();

        await WaitForCompletionAsync(manager, manager.StartDocumentTypeSync(OrganizationId, OfficeIds, CurrentUser, "payment", null, null, healthFix: false));
        await WaitForCompletionAsync(manager, manager.StartDocumentTypeSync(OrganizationId, OfficeIds, CurrentUser, "transfer", null, null, healthFix: false));

        _accountingManager.Verify(m => m.SyncPaymentJournalEntriesAsync(OrganizationId, OfficeIds, CurrentUser, It.IsAny<IProgress<JournalEntrySyncProgress>?>(), true), Times.Once);
        _accountingManager.Verify(m => m.SyncTransferJournalEntriesAsync(OrganizationId, OfficeIds, CurrentUser, It.IsAny<IProgress<JournalEntrySyncProgress>?>(), false), Times.Once);
    }

    [Fact]
    public async Task TargetedDocumentsGoThroughHealthFix()
    {
        var documentId = Guid.NewGuid();
        var manager = CreateManager();

        var jobId = manager.StartDocumentTypeSync(OrganizationId, OfficeIds, CurrentUser, "bill", new[] { documentId, Guid.Empty, documentId }, 3, healthFix: false);
        await WaitForCompletionAsync(manager, jobId);

        _accountingManager.Verify(m => m.SyncJournalEntriesForHealthFixAsync(OrganizationId, OfficeIds, "bill", It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == documentId), 3, CurrentUser, It.IsAny<IProgress<JournalEntrySyncProgress>?>()), Times.Once);
        _accountingManager.Verify(m => m.SyncBillJournalEntriesAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<IProgress<JournalEntrySyncProgress>?>()), Times.Never);
    }

    [Fact]
    public async Task HealthFixReportsHealthFixComplete()
    {
        var manager = CreateManager();

        var status = await WaitForCompletionAsync(manager, manager.StartDocumentTypeSync(OrganizationId, OfficeIds, CurrentUser, "deposit", null, null, healthFix: true));

        Assert.Equal("Health fix complete.", status.Message);
        _accountingManager.Verify(m => m.SyncJournalEntriesForHealthFixAsync(OrganizationId, OfficeIds, "deposit", It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 0), null, CurrentUser, It.IsAny<IProgress<JournalEntrySyncProgress>?>()), Times.Once);
    }

    [Fact]
    public async Task FailedSyncIsReportedAndCompleted()
    {
        _accountingManager.Setup(m => m.SyncReceiptJournalEntriesAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<IProgress<JournalEntrySyncProgress>?>())).ThrowsAsync(new Exception("boom"));
        var manager = CreateManager();

        var status = await WaitForCompletionAsync(manager, manager.StartDocumentTypeSync(OrganizationId, OfficeIds, CurrentUser, "receipt", null, null, healthFix: false));

        Assert.Equal("Sync failed: boom", status.Message);
        Assert.False(status.IsRunning);
    }

    [Fact]
    public async Task ProgressShowsInStatus()
    {
        _accountingManager.Setup(m => m.SyncWorkOrderJournalEntriesAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<IProgress<JournalEntrySyncProgress>?>()))
            .Callback((Guid organizationId, string officeIds, Guid currentUser, IProgress<JournalEntrySyncProgress>? progress) => progress?.Report(new JournalEntrySyncProgress { SyncType = "workOrder", Total = 10, Processed = 4, Status = "Running" }))
            .ReturnsAsync(new JournalEntrySyncResult());
        var manager = CreateManager();

        var jobId = manager.StartDocumentTypeSync(OrganizationId, OfficeIds, CurrentUser, "workOrder", null, null, healthFix: false);
        await WaitForCompletionAsync(manager, jobId);
        var type = await WaitForAsync(() => manager.GetJobStatus(jobId)?.Types.FirstOrDefault(t => t.Processed == 4));

        Assert.Equal(10, type.Total);
        Assert.Equal("Running", type.Status);
        Assert.Equal("Work Orders", type.Label);
    }

    [Fact]
    public async Task DocumentLinksRepairRunsAndListsEveryType()
    {
        var manager = CreateManager();

        var status = await WaitForCompletionAsync(manager, manager.StartDocumentLinksRepair(OrganizationId, OfficeIds, CurrentUser));

        Assert.Equal("Document link repair complete.", status.Message);
        Assert.Equal(14, status.Types.Count);
        Assert.Equal("invoice", status.Types[0].Type);
        Assert.Equal("splitLinkRepair", status.Types[^1].Type);
        _accountingManager.Verify(m => m.RepairDocumentLinksForHealthFixAsync(OrganizationId, OfficeIds, CurrentUser, It.IsAny<IProgress<JournalEntrySyncProgress>?>()), Times.Once);
    }

    [Fact]
    public async Task OwnerApSoftCloseRunsInBackground()
    {
        var called = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var lines = new List<OwnerStatementMonthCloseLine>();
        var endDate = new DateOnly(2026, 11, 30);
        _accountingManager.Setup(m => m.SoftCloseOwnerApJournalEntriesForOwnerStatementMonthAsync(OrganizationId, null, endDate, lines, CurrentUser))
            .Callback(() => called.TrySetResult(true))
            .ReturnsAsync(new CloseAccountingPeriodResult { SuccessCount = 2 });

        CreateManager().QueueOwnerApSoftCloseAfterOwnerStatementMonthClose(OrganizationId, null, endDate, lines, CurrentUser);

        var finished = await Task.WhenAny(called.Task, Task.Delay(TimeSpan.FromSeconds(5)));
        Assert.Same(called.Task, finished);
    }

    [Fact]
    public async Task OwnerApSoftCloseFailureDoesNotThrow()
    {
        var called = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _accountingManager.Setup(m => m.SoftCloseOwnerApJournalEntriesForOwnerStatementMonthAsync(It.IsAny<Guid>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly>(), It.IsAny<IReadOnlyList<OwnerStatementMonthCloseLine>>(), It.IsAny<Guid>()))
            .Callback(() => called.TrySetResult(true))
            .ThrowsAsync(new Exception("database down"));

        var exception = Record.Exception(() => CreateManager().QueueOwnerApSoftCloseAfterOwnerStatementMonthClose(OrganizationId, null, new DateOnly(2026, 11, 30), new List<OwnerStatementMonthCloseLine>(), CurrentUser));

        Assert.Null(exception);
        var finished = await Task.WhenAny(called.Task, Task.Delay(TimeSpan.FromSeconds(5)));
        Assert.Same(called.Task, finished);
    }

    #region Private Helpers

    private JournalEntrySyncJobManager CreateManager()
    {
        return new JournalEntrySyncJobManager(_scopeFactory.Object, NullLogger<JournalEntrySyncJobManager>.Instance);
    }

    private static Task<JournalEntrySyncJobStatus> WaitForCompletionAsync(JournalEntrySyncJobManager manager, string jobId)
    {
        return WaitForAsync(() =>
        {
            var status = manager.GetJobStatus(jobId);
            return status is { IsCompleted: true } ? status : null;
        });
    }

    private static async Task<T> WaitForAsync<T>(Func<T?> probe) where T : class
    {
        for (var attempt = 0; attempt < 200; attempt++)
        {
            var value = probe();
            if (value != null)
                return value;
            await Task.Delay(25);
        }

        throw new TimeoutException("The background job did not reach the expected state within 5 seconds.");
    }

    #endregion
}
