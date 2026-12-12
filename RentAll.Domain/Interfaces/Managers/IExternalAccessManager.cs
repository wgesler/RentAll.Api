using RentAll.Domain.Enums;

namespace RentAll.Domain.Interfaces.Managers;

public interface IExternalAccessManager
{
    Task<ExternalAccessStatus> CheckPropertyApiAccessAsync(Guid organizationId, string? apiKey, int? officeId = null, Guid? partnerVendorId = null);
}
