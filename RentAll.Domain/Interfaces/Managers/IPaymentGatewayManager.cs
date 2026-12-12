using RentAll.Domain.Models;
using RentAll.Domain.Models.Accounting;
using RentAll.Domain.Models.PaymentGateways;

namespace RentAll.Domain.Interfaces.Managers;

public interface IPaymentGatewayManager
{
    Task<List<PaymentGatewayTransactionMatch>> GetTransactionsAsync(Organization organization, int officeId, DateOnly startDate, DateOnly endDate, int? status, bool includesCard, bool includesAch, CancellationToken cancellationToken = default);
    Task<List<PaymentGatewayTransactionMatch>> GetAchReturnsAsync(Organization organization, int officeId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default);
    Task<List<PaymentGatewaySettlement>> GetSettlementsAsync(Organization organization, int officeId, DateOnly startDate, DateOnly endDate, int? status, CancellationToken cancellationToken = default);
    Task<PaymentGatewayChargeOutcome> ChargeCardOnFileAsync(Organization organization, Reservation reservation, ContactCard card, decimal amount, IReadOnlyCollection<Guid>? invoiceIds, Guid? payerContactId, Guid currentUser, CancellationToken cancellationToken = default);
    Task<PaymentGatewayChargeOutcome> ChargeBankOnFileAsync(Organization organization, Reservation reservation, long bankId, string? bankLabel, decimal amount, IReadOnlyCollection<Guid>? invoiceIds, Guid? payerContactId, Guid currentUser, CancellationToken cancellationToken = default);
    Task<(string Url, string Token)> CreatePaymentLinkAsync(Reservation reservation, Guid? payerContactId, bool isContactOnly, Guid createdBy);
    Task<(string RequestUrl, string ResponseUrl)> GetPaymentPagesAsync(Guid organizationId, int officeId);
    Task<PaymentRequestEmailOutcome> SendPaymentRequestEmailAsync(Reservation reservation, Guid? payerContactId, bool isContactOnly, Guid currentUser);
    Task SendPaymentReceivedEmailAsync(PaymentLink link, Reservation reservation, Organization organization, Guid? payerContactId, bool isContactOnly);
    Task<Contact?> GetPayerContactAsync(Reservation reservation, Guid? payerContactId);
    Task<string> CreateCardFormUrlAsync(Organization organization, Reservation reservation, Guid? payerContactId, string redirectUrl, CancellationToken cancellationToken = default);
    Task<PaymentGatewayCardSaveOutcome> SaveCardAsync(Organization organization, Reservation reservation, long cardId, Guid? payerContactId, CancellationToken cancellationToken = default);
    Task<PaymentGatewayBankSaveOutcome> SavePayRequestBankAsync(PaymentLink link, Organization organization, Reservation reservation, Guid? payerContactId, bool isContactOnly, PaymentGatewayBankAccount bankAccount, ContactBank bank, string accountDigits, CancellationToken cancellationToken = default);
    Task<List<ContactCard>> GetChargeableCardsAsync(Reservation reservation, Guid? payerContactId);
    Task<(long? BankId, string? BankLabel)> GetBankOnFileAsync(Reservation reservation, Guid? payerContactId);
    Task<(Guid? PayerContactId, string? ErrorMessage)> ResolveTenantIncidentalsPayerAsync(Reservation reservation, Guid? contactId);
}
