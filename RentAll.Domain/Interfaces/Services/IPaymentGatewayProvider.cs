namespace RentAll.Domain.Interfaces.Services;

/// <summary>Picks the payment gateway an office uses, from its accounting office's payment integration setting.</summary>
public interface IPaymentGatewayProvider
{
    Task<IPaymentGateway> GetForOfficeAsync(Guid organizationId, int officeId);
}
