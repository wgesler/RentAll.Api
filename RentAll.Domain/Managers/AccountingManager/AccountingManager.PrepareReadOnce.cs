using RentAll.Domain.Enums;
using RentAll.Domain.Models;
using System.Collections.Concurrent;

namespace RentAll.Domain.Managers;

public partial class AccountingManager
{
    #region Prepare Read Once
    /// <summary>
    /// The deposit pre-save check (PrepareDepositForSaveAsync) and the transfer pre-save check (CheckTransferForSaveAsync) only read
    /// the database: they write nothing until they return. So while one runs, a record read twice is the same record: each is read once and reused.
    /// Active only during those checks, and never while a health check's office cache is active, which keeps its own reads.
    /// Outside the checks every Read...Async helper below reads the repository directly, exactly as before.
    /// </summary>
    private PrepareReadOnceCache? _prepareReadOnce;

    private sealed class PrepareReadOnceCache
    {
        public ConcurrentDictionary<Guid, Task<JournalEntryLine?>> JournalEntryLines { get; } = new();
        public ConcurrentDictionary<(Guid, Guid), Task<JournalEntry?>> JournalEntries { get; } = new();
        public ConcurrentDictionary<(Guid, Guid), Task<Payment?>> Payments { get; } = new();
        public ConcurrentDictionary<(Guid, Guid), Task<List<JournalEntry>>> JournalEntriesByPaymentId { get; } = new();
        public ConcurrentDictionary<(Guid, Guid), Task<Deposit?>> Deposits { get; } = new();
        public ConcurrentDictionary<(Guid, int), Task<List<Deposit>>> ActiveDepositsByOffice { get; } = new();
        public ConcurrentDictionary<(Guid, int), Task<List<JournalEntry>>> DepositJournalEntriesByOffice { get; } = new();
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
    private Task<Deposit?> ReadDepositByIdAsync(Guid depositId, Guid organizationId)
    {
        var readOnce = _prepareReadOnce;
        return readOnce == null
            ? _accountingRepository.GetDepositByIdAsync(depositId, organizationId)
            : ReadOnceAsync(readOnce.Deposits, (depositId, organizationId), () => _accountingRepository.GetDepositByIdAsync(depositId, organizationId));
    }

    /// <summary>The office's active deposits (with their splits): the same criteria the transfer check always used.</summary>
    private async Task<IEnumerable<Deposit>> ReadActiveDepositsForOfficeAsync(Guid organizationId, int officeId)
    {
        var readOnce = _prepareReadOnce;
        return readOnce == null
            ? await LoadActiveDepositsForOfficeAsync(organizationId, officeId)
            : await ReadOnceAsync(readOnce.ActiveDepositsByOffice, (organizationId, officeId), () => LoadActiveDepositsForOfficeAsync(organizationId, officeId));
    }

    private async Task<List<Deposit>> LoadActiveDepositsForOfficeAsync(Guid organizationId, int officeId)
    {
        return (await _accountingRepository.GetDepositsByCriteriaAsync(new DepositGetCriteria
        {
            OrganizationId = organizationId,
            OfficeIds = officeId.ToString(),
            IsActive = true,
            IncludeInactive = false
        })).ToList();
    }

    /// <summary>Every deposit journal entry for the office, with no start-date window: the same criteria the transfer check always used.</summary>
    private async Task<IEnumerable<JournalEntry>> ReadDepositJournalEntriesForOfficeAsync(Guid organizationId, int officeId)
    {
        var readOnce = _prepareReadOnce;
        return readOnce == null
            ? await LoadDepositJournalEntriesForOfficeAsync(organizationId, officeId)
            : await ReadOnceAsync(readOnce.DepositJournalEntriesByOffice, (organizationId, officeId), () => LoadDepositJournalEntriesForOfficeAsync(organizationId, officeId));
    }

    private async Task<List<JournalEntry>> LoadDepositJournalEntriesForOfficeAsync(Guid organizationId, int officeId)
    {
        return (await _journalEntryRepository.GetJournalEntriesAsync(new JournalEntryGetCriteria
        {
            OrganizationId = organizationId,
            OfficeIds = officeId.ToString(),
            SourceTypeId = (int)SourceType.Deposit,
            // Rematch must see deposit JEs before the accounting-office start date.
            StartDate = DateOnly.MinValue,
            IncludeUnposted = true
        })).ToList();
    }
    #endregion
}
