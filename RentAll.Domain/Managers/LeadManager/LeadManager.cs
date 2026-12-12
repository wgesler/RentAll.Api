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

    #region Owner Form
    /// <summary>
    /// The owner behind a public owner form link. The pasted token is cleaned up first (email clients add invisible characters
    /// and swap hyphens for dashes). Only links that haven't expired are found. TokenMissing when nothing usable was given;
    /// Owner null when the link isn't valid.
    /// </summary>
    public async Task<(LeadOwnerFormShare? Share, LeadOwner? Owner, bool TokenMissing)> GetOwnerFromFormTokenAsync(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return (null, null, true);

        token = token.Trim()
            .Replace("\u00AD", string.Empty, StringComparison.Ordinal)
            .Replace("\u200B", string.Empty, StringComparison.Ordinal)
            .Replace("\u200C", string.Empty, StringComparison.Ordinal)
            .Replace("\u200D", string.Empty, StringComparison.Ordinal)
            .Replace("\uFEFF", string.Empty, StringComparison.Ordinal);
        var buffer = new char[token.Length];
        var written = 0;
        foreach (var ch in token)
        {
            buffer[written++] = ch switch
            {
                '\u2010' or '\u2011' or '\u2012' or '\u2013' or '\u2014' or '\u2015' or '\u2212' or '\uFE58' or '\uFE63' or '\uFF0D' => '-',
                _ => ch
            };
        }
        token = new string(buffer, 0, written);
        if (string.IsNullOrWhiteSpace(token))
            return (null, null, true);

        var tokenHash = ShareToken.ComputeSha256Hex(token);
        var share = await _leadRepository.GetOwnerFormShareByTokenHashAsync(tokenHash);
        if (share == null)
            return (null, null, false);

        var owner = await _leadRepository.GetOwnerByIdAsync(share.OwnerId);
        if (owner == null || owner.OrganizationId != share.OrganizationId)
            return (share, null, false);

        return (share, owner, false);
    }

    /// <summary>
    /// Saves what the owner filled in on the public form: the owner lead, then its inventory information (created the first time).
    /// applyForm copies the form's inventory answers onto the inventory record.
    /// </summary>
    public async Task<(LeadOwner Owner, OwnerInventoryInformation Inventory)> SaveOwnerFormAsync(LeadOwner owner, Action<OwnerInventoryInformation> applyForm, Guid currentUser)
    {
        var updated = await _leadRepository.UpdateOwnerByIdAsync(owner);
        var existingInventory = await _leadRepository.GetOwnerInventoryInformationByOwnerIdAsync(owner.OwnerId, owner.OrganizationId);
        if (existingInventory == null)
        {
            var inventoryToCreate = new OwnerInventoryInformation
            {
                OwnerId = owner.OwnerId,
                OrganizationId = owner.OrganizationId,
                IsActive = true,
                CreatedBy = currentUser
            };
            applyForm(inventoryToCreate);
            existingInventory = await _leadRepository.CreateOwnerInventoryInformationAsync(inventoryToCreate);
        }
        else
        {
            applyForm(existingInventory);
            existingInventory.ModifiedBy = currentUser;
            existingInventory = await _leadRepository.UpdateOwnerInventoryInformationByIdAsync(existingInventory);
        }

        return (updated, existingInventory);
    }
    #endregion
}
