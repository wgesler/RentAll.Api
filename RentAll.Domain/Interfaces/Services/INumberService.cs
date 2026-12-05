using RentAll.Domain.Models.Accounting;

namespace RentAll.Domain.Interfaces.Services;

public interface INumberService
{
    Task<NumberSession> CreateSessionAsync(string? acctCodeSecretName, string? tokenSecretName, CancellationToken cancellationToken = default);
    /// <summary>Save Card on File PayForm (PF) at $0: the payer saves a card as an annual consent.</summary>
    Task<string> CreatePayFormUrlAsync(NumberSession session, NumberPayForm payForm, CancellationToken cancellationToken = default);
    Task<NumberConsent?> GetConsentAsync(NumberSession session, long consentId, CancellationToken cancellationToken = default);
    Task<NumberStoredCardChargeResult> ChargeStoredCardAsync(NumberSession session, NumberStoredCardCharge charge, CancellationToken cancellationToken = default);
    Task<NumberStoredCardChargeResult> ChargeBankAccountAsync(NumberSession session, long consentId, decimal amount, CancellationToken cancellationToken = default);
    /// <summary>Saves a bank account as an ACH consent with no debit (ACH/Combo, Amount 0).</summary>
    Task<NumberAchConsentResult> CreateAchConsentAsync(NumberSession session, NumberAchConsentRequest ach, CancellationToken cancellationToken = default);
    /// <summary>Number's card transaction search (Query/Transaction) with a Number query string.</summary>
    Task<IReadOnlyList<NumberReportTransaction>> QueryCardTransactionsAsync(NumberSession session, string query, CancellationToken cancellationToken = default);
    /// <summary>Number's ACH transaction search (Query/ACHTransaction) with a Number query string.</summary>
    Task<IReadOnlyList<NumberReportTransaction>> QueryAchTransactionsAsync(NumberSession session, string query, CancellationToken cancellationToken = default);
    /// <summary>Number's settlement batches (Query/BatchLog) with a Number query string.</summary>
    Task<IReadOnlyList<NumberBatchLog>> QueryBatchLogsAsync(NumberSession session, string query, CancellationToken cancellationToken = default);
}
