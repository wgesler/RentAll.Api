using RentAll.Domain.Enums;
using RentAll.Domain.Models;
using RentAll.Domain.Models.PaymentGateways;

namespace RentAll.Domain.Interfaces.Services;

/// <summary>
/// One card / ACH provider (Number today). Each call is for one office; the gateway handles its own sign-in.
/// Status values and codes pass through as the provider's own: no translation.
/// </summary>
public interface IPaymentGateway
{
    PaymentIntegrationType IntegrationType { get; }
    Task<string> CreateCardFormUrlAsync(Organization organization, int officeId, PaymentGatewayCardForm cardForm, CancellationToken cancellationToken = default);
    Task<PaymentGatewayCard?> GetSavedCardAsync(Organization organization, int officeId, long cardId, CancellationToken cancellationToken = default);
    Task<PaymentGatewayChargeResult> ChargeSavedCardAsync(Organization organization, int officeId, PaymentGatewayCardCharge charge, CancellationToken cancellationToken = default);
    Task<PaymentGatewayBankResult> SaveBankAccountAsync(Organization organization, int officeId, PaymentGatewayBankAccount bankAccount, CancellationToken cancellationToken = default);
    Task<PaymentGatewayChargeResult> ChargeSavedBankAsync(Organization organization, int officeId, long bankId, decimal amount, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PaymentGatewayTransaction>> GetCardTransactionsAsync(Organization organization, int officeId, DateOnly startDate, DateOnly endDate, int? status, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PaymentGatewayTransaction>> GetAchTransactionsAsync(Organization organization, int officeId, DateOnly startDate, DateOnly endDate, int? status, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PaymentGatewayTransaction>> GetAchReturnsAsync(Organization organization, int officeId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PaymentGatewaySettlement>> GetSettlementsAsync(Organization organization, int officeId, DateOnly startDate, DateOnly endDate, int? status, CancellationToken cancellationToken = default);
}
