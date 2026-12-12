using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Models;
using System.Collections.Concurrent;

namespace RentAll.Domain.Managers;

/// <summary>
/// Background journal-entry jobs: the Health screen's fix buttons and the owner AP soft close after an owner statement month close.
/// For the fix buttons: start a job, run it on its own thread
/// (with its own AccountingManager), track progress in memory, and report status. Finished jobs are kept for 10 minutes.
/// </summary>
public class JournalEntrySyncJobManager : IJournalEntrySyncJobManager
{
    private static readonly ConcurrentDictionary<string, JournalEntrySyncJob> SyncJobs = new();

    private static readonly HashSet<string> DocumentTypeSyncTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "invoice",
        "payment",
        "bill",
        "receipt",
        "workOrder",
        "deposit",
        "transfer"
    };

    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<JournalEntrySyncJobManager> _logger;

    public JournalEntrySyncJobManager(IServiceScopeFactory serviceScopeFactory, ILogger<JournalEntrySyncJobManager> logger)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
    }

    #region Start
    public bool IsDocumentTypeSyncSupported(string? syncType)
    {
        var normalized = NormalizeSyncType(syncType);
        return !string.IsNullOrWhiteSpace(normalized) && DocumentTypeSyncTypes.Contains(normalized);
    }

    public string StartDocumentTypeSync(Guid organizationId, string officeIds, Guid currentUser, string? syncType, Guid[]? documentIds, int? paymentKindId, bool healthFix)
    {
        var normalizedSyncType = NormalizeSyncType(syncType);
        if (healthFix)
            _logger.LogInformation("[HealthFixTrace] Start SyncType={SyncType} PaymentKindId={PaymentKindId} DocumentCount={DocumentCount}", normalizedSyncType, paymentKindId, documentIds?.Length ?? 0);

        var jobId = Guid.NewGuid().ToString("N");
        var job = CreateDocumentTypeSyncJob(jobId, normalizedSyncType);
        PruneCompletedSyncJobs();
        SyncJobs[jobId] = job;

        _ = Task.Run(() => RunDocumentTypeJournalEntriesSyncJobAsync(job, normalizedSyncType, organizationId, officeIds, currentUser, documentIds, paymentKindId, healthFix));
        return jobId;
    }

    public string StartDocumentLinksRepair(Guid organizationId, string officeIds, Guid currentUser)
    {
        var jobId = Guid.NewGuid().ToString("N");
        var job = CreateSyncJob(jobId);
        PruneCompletedSyncJobs();
        SyncJobs[jobId] = job;

        _ = Task.Run(() => RunDocumentLinksRepairJobAsync(job, organizationId, officeIds, currentUser));
        return jobId;
    }
    #endregion

    #region Owner Statement Month Close
    /// <summary>
    /// After an owner statement month close: soft-closes the owners' AP journal entries for the month in the background
    /// (with its own AccountingManager), so the close itself returns right away. Failures are logged.
    /// </summary>
    public void QueueOwnerApSoftCloseAfterOwnerStatementMonthClose(Guid organizationId, DateOnly? startDate, DateOnly endDate, IReadOnlyList<OwnerStatementMonthCloseLine> lines, Guid currentUser)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = _serviceScopeFactory.CreateScope();
                var accountingManager = scope.ServiceProvider.GetRequiredService<IAccountingManager>();
                var softCloseResult = await accountingManager.SoftCloseOwnerApJournalEntriesForOwnerStatementMonthAsync(organizationId, startDate, endDate, lines, currentUser);
                if (softCloseResult.FailedCount > 0)
                {
                    _logger.LogError(
                        "[OwnerStatementMonthClose] Background owner AP soft close completed with {SuccessCount} success and {FailedCount} failures for organization {OrganizationId}. Errors: {Errors}",
                        softCloseResult.SuccessCount,
                        softCloseResult.FailedCount,
                        organizationId,
                        string.Join("; ", softCloseResult.Errors));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[OwnerStatementMonthClose] Background owner AP soft close failed for organization {OrganizationId}", organizationId);
            }
        });
    }
    #endregion

    #region Status
    /// <summary>
    /// A copy of the job's current state, or null when there is no such job (or it finished more than 10 minutes ago).
    /// </summary>
    public JournalEntrySyncJobStatus? GetJobStatus(string jobId)
    {
        PruneCompletedSyncJobs();

        if (!SyncJobs.TryGetValue(jobId, out var job))
            return null;

        lock (job.SyncRoot)
        {
            return new JournalEntrySyncJobStatus
            {
                JobId = job.JobId,
                IsRunning = job.IsRunning,
                IsCompleted = job.IsCompleted,
                Message = job.Message,
                Types = job.Types.Values
                    .OrderBy(t => GetSyncTypeSortOrder(t.Type))
                    .Select(CloneSyncTypeStatus)
                    .ToList()
            };
        }
    }
    #endregion

    #region Jobs
    private static JournalEntrySyncJob CreateSyncJob(string jobId)
    {
        var job = new JournalEntrySyncJob
        {
            JobId = jobId,
            IsRunning = true,
            IsCompleted = false,
            Message = "Sync started."
        };

        foreach (var (type, label) in GetSyncTypeMap())
        {
            job.Types[type] = new JournalEntrySyncTypeStatus
            {
                Type = type,
                Label = label,
                Status = "Pending"
            };
        }

        return job;
    }

    private static JournalEntrySyncJob CreateDocumentTypeSyncJob(string jobId, string syncType)
    {
        var label = GetSyncTypeMap()
            .FirstOrDefault(map => string.Equals(map.Type, syncType, StringComparison.OrdinalIgnoreCase))
            .Label;

        var job = new JournalEntrySyncJob
        {
            JobId = jobId,
            IsRunning = true,
            IsCompleted = false,
            Message = "Sync started."
        };

        job.Types[syncType] = new JournalEntrySyncTypeStatus
        {
            Type = syncType,
            Label = string.IsNullOrWhiteSpace(label) ? syncType : label,
            Status = "Pending"
        };

        return job;
    }

    private async Task RunDocumentTypeJournalEntriesSyncJobAsync(JournalEntrySyncJob job, string syncType, Guid organizationId, string officeIds, Guid currentUser, Guid[]? documentIds = null, int? paymentKindId = null, bool healthFix = false)
    {
        var progress = new Progress<JournalEntrySyncProgress>(update => ApplySyncProgress(job, update));
        var targetedDocumentIds = documentIds?
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray() ?? [];

        try
        {
            if (healthFix)
            {
                SetSyncJobMessage(job, targetedDocumentIds.Length > 0
                    ? $"Fixing {targetedDocumentIds.Length} {syncType} document(s)..."
                    : $"Scanning office for broken {syncType} documents...");
                await RunScopedJournalEntrySyncAsync(manager => manager.SyncJournalEntriesForHealthFixAsync(organizationId, officeIds, syncType, targetedDocumentIds, paymentKindId, currentUser, progress));
                SetSyncJobMessage(job, "Health fix complete.");
                return;
            }

            SetSyncJobMessage(job, targetedDocumentIds.Length > 0
                ? $"Fixing {targetedDocumentIds.Length} {syncType} document(s)..."
                : $"Syncing {syncType}...");
            await RunScopedJournalEntrySyncAsync(async manager =>
            {
                if (targetedDocumentIds.Length > 0)
                {
                    await manager.SyncJournalEntriesForHealthFixAsync(organizationId, officeIds, syncType, targetedDocumentIds, paymentKindId, currentUser, progress);
                    return;
                }

                switch (syncType)
                {
                    case "invoice":
                        await manager.SyncInvoiceJournalEntriesAsync(organizationId, officeIds, currentUser, progress);
                        break;
                    case "payment":
                        await manager.SyncPaymentJournalEntriesAsync(organizationId, officeIds, currentUser, progress, syncDocumentLinksAtEnd: true);
                        break;
                    case "bill":
                        await manager.SyncBillJournalEntriesAsync(organizationId, officeIds, currentUser, progress);
                        break;
                    case "receipt":
                        await manager.SyncReceiptJournalEntriesAsync(organizationId, officeIds, currentUser, progress);
                        break;
                    case "workOrder":
                        await manager.SyncWorkOrderJournalEntriesAsync(organizationId, officeIds, currentUser, progress);
                        break;
                    case "deposit":
                        await manager.SyncDepositJournalEntriesAsync(organizationId, officeIds, currentUser, progress, syncDocumentLinksAtEnd: true);
                        break;
                    case "transfer":
                        await manager.SyncTransferJournalEntriesAsync(organizationId, officeIds, currentUser, progress, syncDocumentLinksAtEnd: false);
                        break;
                    default:
                        throw new Exception($"Sync type '{syncType}' is not supported.");
                }
            });
            SetSyncJobMessage(job, "Sync complete.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error running document-type journal-entry sync job {JobId} ({SyncType})", job.JobId, syncType);
            SetSyncJobMessage(job, $"Sync failed: {ex.Message}");
        }
        finally
        {
            CompleteSyncJob(job);
        }
    }

    private async Task RunDocumentLinksRepairJobAsync(JournalEntrySyncJob job, Guid organizationId, string officeIds, Guid currentUser)
    {
        var progress = new Progress<JournalEntrySyncProgress>(update => ApplySyncProgress(job, update));

        try
        {
            SetSyncJobMessage(job, "Syncing document links and repairing split links...");
            await RunScopedJournalEntrySyncAsync(manager => manager.RepairDocumentLinksForHealthFixAsync(organizationId, officeIds, currentUser, progress));
            SetSyncJobMessage(job, "Document link repair complete.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error running document link repair job {JobId}", job.JobId);
            SetSyncJobMessage(job, $"Document link repair failed: {ex.Message}");
        }
        finally
        {
            CompleteSyncJob(job);
        }
    }

    // The job outlives the web request, so it gets its own scope (and its own AccountingManager and connections).
    private async Task RunScopedJournalEntrySyncAsync(Func<IAccountingManager, Task> syncAction)
    {
        using var scope = _serviceScopeFactory.CreateScope();
        var scopedAccountingManager = scope.ServiceProvider.GetRequiredService<IAccountingManager>();
        await syncAction(scopedAccountingManager);
    }
    #endregion

    #region Job State
    private static void CompleteSyncJob(JournalEntrySyncJob job)
    {
        lock (job.SyncRoot)
        {
            job.IsRunning = false;
            job.IsCompleted = true;
            job.CompletedUtc = DateTime.UtcNow;
        }
    }

    private static void PruneCompletedSyncJobs()
    {
        var cutoffUtc = DateTime.UtcNow.AddMinutes(-10);
        foreach (var pair in SyncJobs)
        {
            var shouldRemove = false;
            lock (pair.Value.SyncRoot)
            {
                shouldRemove = pair.Value.IsCompleted && pair.Value.CompletedUtc is DateTime completedUtc && completedUtc <= cutoffUtc;
            }

            if (shouldRemove)
                SyncJobs.TryRemove(pair.Key, out _);
        }
    }

    private static void SetSyncJobMessage(JournalEntrySyncJob job, string message)
    {
        lock (job.SyncRoot)
        {
            job.Message = message;
        }
    }

    private static void ApplySyncProgress(JournalEntrySyncJob job, JournalEntrySyncProgress update)
    {
        var type = NormalizeSyncType(update.SyncType);
        if (string.IsNullOrWhiteSpace(type))
            return;

        lock (job.SyncRoot)
        {
            if (!job.Types.TryGetValue(type, out var status))
            {
                status = new JournalEntrySyncTypeStatus { Type = type };
                job.Types[type] = status;
            }

            status.Total = update.Total;
            status.Processed = update.Processed;
            status.Skipped = update.Skipped;
            status.Errors = update.Errors;
            status.ErrorMessages = update.ErrorMessages?.ToList() ?? [];
            status.Status = string.IsNullOrWhiteSpace(update.Status) ? status.Status : update.Status;
        }
    }
    #endregion

    #region Sync Types
    private static IEnumerable<(string Type, string Label)> GetSyncTypeMap()
    {
        return
        [
            ("invoice", "Invoices"),
            ("payment", "Payments"),
            ("bill", "Bills"),
            ("receipt", "Receipts"),
            ("workOrder", "Work Orders"),
            ("deposit", "Deposits"),
            ("transfer", "Transfers"),
            ("departureFee", "Departure Fees"),
            ("linenAndTowelFee", "Linen & Towel Fees"),
            ("retainedEarnings", "Retained Earnings"),
            ("documentLinkPayment", "Document Links (Payments)"),
            ("documentLinkDeposit", "Document Links (Deposits)"),
            ("documentLinkTransfer", "Document Links (Transfers)"),
            ("splitLinkRepair", "Deposit/Transfer Split Link Repair")
        ];
    }

    private static string NormalizeSyncType(string? syncType)
    {
        return GetSyncTypeMap()
            .FirstOrDefault(map => string.Equals(map.Type, syncType, StringComparison.OrdinalIgnoreCase))
            .Type ?? string.Empty;
    }

    private static int GetSyncTypeSortOrder(string syncType)
    {
        return syncType switch
        {
            "invoice" => 1,
            "payment" => 2,
            "bill" => 3,
            "receipt" => 4,
            "workOrder" => 5,
            "deposit" => 6,
            "transfer" => 7,
            "departureFee" => 8,
            "linenAndTowelFee" => 9,
            "retainedEarnings" => 10,
            "documentLinkPayment" => 11,
            "documentLinkDeposit" => 12,
            "documentLinkTransfer" => 13,
            "splitLinkRepair" => 14,
            _ => int.MaxValue
        };
    }

    private static JournalEntrySyncTypeStatus CloneSyncTypeStatus(JournalEntrySyncTypeStatus status)
    {
        var label = GetSyncTypeMap()
            .FirstOrDefault(map => string.Equals(map.Type, status.Type, StringComparison.OrdinalIgnoreCase))
            .Label;

        return new JournalEntrySyncTypeStatus
        {
            Type = status.Type,
            Label = string.IsNullOrWhiteSpace(label) ? status.Label : label,
            Total = status.Total,
            Processed = status.Processed,
            Skipped = status.Skipped,
            Errors = status.Errors,
            ErrorMessages = status.ErrorMessages?.ToList() ?? [],
            Status = status.Status
        };
    }
    #endregion
}
