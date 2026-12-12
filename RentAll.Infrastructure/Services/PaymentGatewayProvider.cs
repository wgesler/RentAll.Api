using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;

namespace RentAll.Infrastructure.Services;

/// <summary>Picks the payment gateway an office uses, from its accounting office's payment integration setting.</summary>
public class PaymentGatewayProvider : IPaymentGatewayProvider
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IEnumerable<IPaymentGateway> _paymentGateways;

    public PaymentGatewayProvider(IOrganizationRepository organizationRepository, IEnumerable<IPaymentGateway> paymentGateways)
    {
        _organizationRepository = organizationRepository;
        _paymentGateways = paymentGateways;
    }

    public async Task<IPaymentGateway> GetForOfficeAsync(Guid organizationId, int officeId)
    {
        var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(organizationId, officeId);
        var integrationType = (PaymentIntegrationType)(accountingOffice?.PaymentIntegrationTypeId ?? (int)PaymentIntegrationType.None);
        if (integrationType == PaymentIntegrationType.None)
            throw new InvalidOperationException("This office does not have a payment gateway set up.");

        return _paymentGateways.FirstOrDefault(gateway => gateway.IntegrationType == integrationType)
            ?? throw new InvalidOperationException($"The {integrationType} payment gateway is not available.");
    }
}
