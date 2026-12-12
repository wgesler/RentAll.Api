using Microsoft.Extensions.Logging;
using RentAll.Domain.Constants;
using RentAll.Domain.Enums;
using RentAll.Domain.Helpers;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Models.Leads;

namespace RentAll.Domain.Managers;

public class LeadManager : ILeadManager
{
    private readonly ILeadRepository _leadRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IExternalApiKeyService _externalApiKeyService;
    private readonly IPropertyUploadLogManager _propertyUploadLogManager;
    private readonly ILogger<LeadManager> _logger;

    public LeadManager(ILeadRepository leadRepository, IOrganizationRepository organizationRepository, IExternalApiKeyService externalApiKeyService, IPropertyUploadLogManager propertyUploadLogManager, ILogger<LeadManager> logger)
    {
        _leadRepository = leadRepository;
        _organizationRepository = organizationRepository;
        _externalApiKeyService = externalApiKeyService;
        _propertyUploadLogManager = propertyUploadLogManager;
        _logger = logger;
    }

    #region Owner Form Share
    /// <summary>
    /// Creates (or replaces) the owner's form share link. Good for 14 days. Only the token hash is stored; the token is returned once.
    /// </summary>
    public async Task<(LeadOwnerFormShare Share, string Token)> CreateOwnerFormShareLinkAsync(int ownerId, Guid organizationId)
    {
        var token = ShareToken.Generate();
        var tokenHash = ShareToken.ComputeSha256Hex(token);

        var share = new LeadOwnerFormShare
        {
            ShareId = Guid.NewGuid(),
            OwnerId = ownerId,
            OrganizationId = organizationId,
            TokenHash = tokenHash,
            ExpiresOn = DateTimeOffset.UtcNow.AddDays(14)
        };

        var created = await _leadRepository.UpsertOwnerFormShareByOwnerIdAsync(share);
        return (created, token);
    }
    #endregion

    #region Owner Agreement Information
    /// <summary>
    /// Adds the agreement information when none exists for this exact scope (org/office/property), otherwise updates it.
    /// </summary>
    public async Task<OwnerAgreementInformation> UpsertOwnerAgreementInformationAsync(OwnerAgreementInformation agreementInformation, Guid organizationId)
    {
        var existing = await _leadRepository.GetOwnerAgreementInformationByExactScopeAsync(organizationId, agreementInformation.OfficeId, agreementInformation.PropertyId);
        if (existing == null)
            return await _leadRepository.CreateOwnerAgreementInformationAsync(agreementInformation);

        return await _leadRepository.UpdateOwnerAgreementInformationByIdAsync(agreementInformation);
    }
    #endregion

    #region Owner Inventory Information
    /// <summary>
    /// Adds the owner's inventory information when none exists, otherwise updates it.
    /// </summary>
    public async Task<OwnerInventoryInformation> UpsertOwnerInventoryInformationAsync(OwnerInventoryInformation inventoryInformation, int ownerId, Guid organizationId)
    {
        var existing = await _leadRepository.GetOwnerInventoryInformationByOwnerIdAsync(ownerId, organizationId);
        if (existing == null)
            return await _leadRepository.CreateOwnerInventoryInformationAsync(inventoryInformation);

        return await _leadRepository.UpdateOwnerInventoryInformationByIdAsync(inventoryInformation);
    }
    #endregion

    #region External Leads
    public Task<ExternalIntakeStatus> CreateExternalGeneralLeadAsync(LeadGeneral lead, string? apiKey) => CreateExternalLeadAsync(lead.OrganizationId, lead.OfficeId, apiKey, () => _leadRepository.CreateGeneralAsync(lead), "general");

    public Task<ExternalIntakeStatus> CreateExternalRentalLeadAsync(LeadRental lead, string? apiKey) => CreateExternalLeadAsync(lead.OrganizationId, lead.OfficeId, apiKey, () => _leadRepository.CreateRentalAsync(lead), "rental");

    public Task<ExternalIntakeStatus> CreateExternalPartnerLeadAsync(LeadPartner lead, string? apiKey) => CreateExternalLeadAsync(lead.OrganizationId, lead.OfficeId, apiKey, () => _leadRepository.CreatePartnerAsync(lead), "partner");

    public Task<ExternalIntakeStatus> CreateExternalOwnerLeadAsync(LeadOwner lead, string? apiKey) => CreateExternalLeadAsync(lead.OrganizationId, lead.OfficeId, apiKey, () => _leadRepository.CreateOwnerAsync(lead), "owner");

    /// <summary>
    /// Shared steps for every external lead: the organization must exist, the API key must match the org's lead key,
    /// and the office must belong to the org. A save failure is logged to the upload log.
    /// </summary>
    private async Task<ExternalIntakeStatus> CreateExternalLeadAsync(Guid organizationId, int officeId, string? apiKey, Func<Task> save, string leadKind)
    {
        var organization = await _organizationRepository.GetOrganizationByIdAsync(organizationId);
        if (organization == null)
            return ExternalIntakeStatus.InvalidOrganization;

        if (!await _externalApiKeyService.IsApiKeyValidAsync(apiKey, organization.GetExternalLeadKeyVaultSecretName()))
            return ExternalIntakeStatus.InvalidApiKey;

        try
        {
            var office = await _organizationRepository.GetOfficeByIdAsync(officeId, organization.OrganizationId);
            if (office == null)
                return ExternalIntakeStatus.InvalidOffice;

            await save();
            return ExternalIntakeStatus.Saved;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating external {LeadKind} lead intake request", leadKind);
            await LogExternalLeadSaveFailureAsync(organizationId, officeId, ex);
            return ExternalIntakeStatus.SaveFailed;
        }
    }

    private Task LogExternalLeadSaveFailureAsync(Guid organizationId, int officeId, Exception ex)
    {
        var message = ex.InnerException?.Message ?? ex.Message;
        if (string.IsNullOrWhiteSpace(message))
            message = "An error occurred while saving the lead";

        return _propertyUploadLogManager.LogExternalSaveFailureAsync(organizationId, officeId, null, null, PropertyUploadLogEvents.LeadCreate, PropertyUploadLogOperations.CreateLead, message);
    }
    #endregion
}
