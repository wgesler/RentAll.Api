using RentAll.Domain.Models;
using System.Collections.Concurrent;

namespace RentAll.Domain.Managers;

public partial class AccountingManager
{
    #region Prepare Read Once
    /// <summary>
    /// The deposit pre-save check (PrepareDepositForSaveAsync) only reads the database: it writes nothing until it returns.
    /// So while it runs, a journal line, journal entry or payment read twice is the same record: each is read once and reused.
    /// Active only during that check, and never while a health check's office cache is active, which keeps its own reads.
    /// Outside the check every Read...Async helper below reads the repository directly, exactly as before.
    /// </summary>
    private PrepareReadOnceCache? _prepareReadOnce;

    private sealed class PrepareReadOnceCache
    {
        public ConcurrentDictionary<Guid, Task<JournalEntryLine?>> JournalEntryLines { get; } = new();
        public ConcurrentDictionary<(Guid, Guid), Task<JournalEntry?>> JournalEntries { get; } = new();
        public ConcurrentDictionary<(Guid, Guid), Task<Payment?>> Payments { get; } = new();
        public ConcurrentDictionary<(Guid, Guid), Task<List<JournalEntry>>> JournalEntriesByPaymentId { get; } = new();
    }

    /// <summary>Starts read-once for the pre-save check. Returns true when this call started it (and must end it).</summary>
    private bool BeginPrepareReadOnce()
    {
        if (_officeSyncCache != null || _prepareReadOnce != null)
            return false;

        _prepareReadOnce = new PrepareReadOnceCache();
        return true;
    }

    private void EndPrepareReadOnce()
    {
        _prepareReadOnce = null;
    }

    private static async Task<T> ReadOnceAsync<TKey, T>(ConcurrentDictionary<TKey, Task<T>> reads, TKey key, Func<Task<T>> read) where TKey : notnull
    {
        var task = reads.GetOrAdd(key, _ => read());
        try
        {
            return await task;
        }
        catch
        {
            reads.TryRemove(key, out _);
            throw;
        }
    }

    private Task<JournalEntryLine?> ReadJournalEntryLineByIdAsync(Guid journalEntryLineId)
    {
        var readOnce = _prepareReadOnce;
        return readOnce == null
            ? _journalEntryRepository.GetJournalEntryLineByIdAsync(journalEntryLineId)
            : ReadOnceAsync(readOnce.JournalEntryLines, journalEntryLineId, () => _journalEntryRepository.GetJournalEntryLineByIdAsync(journalEntryLineId));
    }

    private Task<JournalEntry?> ReadJournalEntryByIdAsync(Guid journalEntryId, Guid organizationId)
    {
        var readOnce = _prepareReadOnce;
        return readOnce == null
            ? _journalEntryRepository.GetJournalEntryByIdAsync(journalEntryId, organizationId)
            : ReadOnceAsync(readOnce.JournalEntries, (journalEntryId, organizationId), () => _journalEntryRepository.GetJournalEntryByIdAsync(journalEntryId, organizationId));
    }

    private Task<Payment?> ReadPaymentByIdAsync(Guid paymentId, Guid organizationId)
    {
        var readOnce = _prepareReadOnce;
        return readOnce == null
            ? _accountingRepository.GetPaymentByIdAsync(paymentId, organizationId)
            : ReadOnceAsync(readOnce.Payments, (paymentId, organizationId), () => _accountingRepository.GetPaymentByIdAsync(paymentId, organizationId));
    }

    private Task<List<JournalEntry>> ReadJournalEntriesByPaymentIdAsync(Guid organizationId, Guid paymentId)
    {
        var readOnce = _prepareReadOnce;
        return readOnce == null
            ? LoadJournalEntriesByPaymentIdAsync(organizationId, paymentId)
            : ReadOnceAsync(readOnce.JournalEntriesByPaymentId, (organizationId, paymentId), () => LoadJournalEntriesByPaymentIdAsync(organizationId, paymentId));
    }

    private async Task<List<JournalEntry>> LoadJournalEntriesByPaymentIdAsync(Guid organizationId, Guid paymentId)
    {
        return (await _journalEntryRepository.GetJournalEntriesByPaymentIdAsync(new JournalEntryGetByPaymentIdCriteria
        {
            OrganizationId = organizationId,
            PaymentId = paymentId
        })).ToList();
    }
    #endregion
}
