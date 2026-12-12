using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;

namespace RentAll.Domain.Managers;

/// <summary>
/// Who may call the external property API (properties, owners, contacts, reservations): the organization must exist,
/// the API key must match the organization's property key, and (when given) the office and partner vendor must belong to it.
/// </summary>
public class ExternalAccessManager : IExternalAccessManager
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IContactRepository _contactRepository;
    private readonly IExternalApiKeyService _externalApiKeyService;

    public ExternalAccessManager(IOrganizationRepository organizationRepository, IContactRepository contactRepository, IExternalApiKeyService externalApiKeyService)
    {
        _organizationRepository = organizationRepository;
        _contactRepository = contactRepository;
        _externalApiKeyService = externalApiKeyService;
    }

    #region Property Api Access
    public async Task<ExternalAccessStatus> CheckPropertyApiAccessAsync(Guid organizationId, string? apiKey, int? officeId = null, Guid? partnerVendorId = null)
    {
        var organization = await _organizationRepository.GetOrganizationByIdAsync(organizationId);
        if (organization == null)
            return ExternalAccessStatus.InvalidOrganization;

        if (!await _externalApiKeyService.IsApiKeyValidAsync(apiKey, organization.GetExternalPropertyKeyVaultSecretName()))
            return ExternalAccessStatus.InvalidApiKey;

        if (officeId.HasValue)
        {
            var office = await _organizationRepository.GetOfficeByIdAsync(officeId.Value, organizationId);
            if (office == null)
                return ExternalAccessStatus.InvalidOffice;
        }

        if (partnerVendorId.HasValue)
        {
            if (partnerVendorId.Value == Guid.Empty)
                return ExternalAccessStatus.VendorRequired;

            var partner = await _contactRepository.GetContactByIdsAsync(partnerVendorId.Value, organizationId);
            if (partner == null || partner.EntityType != EntityType.Vendor)
                return ExternalAccessStatus.InvalidVendor;
        }

        return ExternalAccessStatus.Allowed;
    }
    #endregion
}
