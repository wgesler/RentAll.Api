using RentAll.Domain.Models;
using RentAll.Domain.Models.PaymentGateways;

namespace RentAll.Domain.Managers;

public partial class PaymentGatewayManager
{
    #region Reports
    /// <summary>Every card and ACH transaction in the range, matched to the RentAll payment recorded for it.</summary>
    public async Task<List<PaymentGatewayTransactionMatch>> GetTransactionsAsync(Organization organization, int officeId, DateOnly startDate, DateOnly endDate, int? status, bool includesCard, bool includesAch, CancellationToken cancellationToken = default)
    {
        var gateway = await _paymentGatewayProvider.GetForOfficeAsync(organization.OrganizationId, officeId);
        var transactions = new List<PaymentGatewayTransaction>();
        if (includesCard)
            transactions.AddRange(await gateway.GetCardTransactionsAsync(organization, officeId, startDate, endDate, status, cancellationToken));
        if (includesAch)
            transactions.AddRange(await gateway.GetAchTransactionsAsync(organization, officeId, startDate, endDate, status, cancellationToken));
        return await MatchPaymentsAsync(organization.OrganizationId, officeId, transactions);
    }

    /// <summary>ACH debits the bank returned, created in the range, with the RentAll payment to reverse.</summary>
    public async Task<List<PaymentGatewayTransactionMatch>> GetAchReturnsAsync(Organization organization, int officeId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
    {
        var gateway = await _paymentGatewayProvider.GetForOfficeAsync(organization.OrganizationId, officeId);
        var transactions = await gateway.GetAchReturnsAsync(organization, officeId, startDate, endDate, cancellationToken);
        return await MatchPaymentsAsync(organization.OrganizationId, officeId, transactions);
    }

    /// <summary>The gateway's settlement batches created in the range, newest first.</summary>
    public async Task<List<PaymentGatewaySettlement>> GetSettlementsAsync(Organization organization, int officeId, DateOnly startDate, DateOnly endDate, int? status, CancellationToken cancellationToken = default)
    {
        var gateway = await _paymentGatewayProvider.GetForOfficeAsync(organization.OrganizationId, officeId);
        var settlements = await gateway.GetSettlementsAsync(organization, officeId, startDate, endDate, status, cancellationToken);
        return settlements.OrderByDescending(settlement => settlement.CreatedOn).ToList();
    }

    /// <summary>Newest first, each with the RentAll payment recorded for its transaction ID.</summary>
    private async Task<List<PaymentGatewayTransactionMatch>> MatchPaymentsAsync(Guid organizationId, int officeId, IReadOnlyList<PaymentGatewayTransaction> transactions)
    {
        var payments = await _accountingRepository.GetPaymentsByNumberTxIdsAsync(organizationId, officeId, transactions.Select(transaction => transaction.TxId));
        var paymentsByTxId = payments.GroupBy(payment => (long)payment.NumberTxId).ToDictionary(group => group.Key, group => group.OrderByDescending(payment => payment.IsActive).First());
        return transactions
            .OrderByDescending(transaction => transaction.CreatedOn)
            .Select(transaction => new PaymentGatewayTransactionMatch { Transaction = transaction, Payment = paymentsByTxId.GetValueOrDefault(transaction.TxId) })
            .ToList();
    }
    #endregion
}
