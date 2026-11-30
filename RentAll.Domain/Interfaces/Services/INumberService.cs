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
}
