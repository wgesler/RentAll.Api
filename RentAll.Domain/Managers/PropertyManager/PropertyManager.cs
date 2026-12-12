using Microsoft.Extensions.Logging;
using RentAll.Domain.Enums;
using RentAll.Domain.Helpers;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Properties;

namespace RentAll.Domain.Managers;

public partial class PropertyManager : IPropertyManager
{
    private readonly IPropertyRepository _propertyRepository;
    private readonly IContactRepository _contactRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IFileUrlImporter _fileUrlImporter;
    private readonly IFileService _fileService;
    private readonly IPropertyUploadLogManager _propertyUploadLogManager;
    private readonly ILeadRepository _leadRepository;
    private readonly IEncryptionService _encryptionService;
    private readonly ILogger<PropertyManager> _logger;

    public PropertyManager(
        IPropertyRepository propertyRepository,
        IContactRepository contactRepository,
        IOrganizationRepository organizationRepository,
        IFileUrlImporter fileUrlImporter,
        IFileService fileService,
        IPropertyUploadLogManager propertyUploadLogManager,
        ILeadRepository leadRepository,
        IEncryptionService encryptionService,
        ILogger<PropertyManager> logger)
    {
        _propertyRepository = propertyRepository;
        _contactRepository = contactRepository;
        _organizationRepository = organizationRepository;
        _fileUrlImporter = fileUrlImporter;
        _fileService = fileService;
        _propertyUploadLogManager = propertyUploadLogManager;
        _leadRepository = leadRepository;
        _encryptionService = encryptionService;
        _logger = logger;
    }

    public async Task UpdatePropertyOfficeAsync(Property p, Guid currentUser)
    {
        if (p.Owner1Id is { } owner1Id && owner1Id != Guid.Empty)
        {
            var contact = await _contactRepository.GetContactByIdsAsync(owner1Id, p.OrganizationId);
            if (contact == null)
                return;

            contact.OfficeId = p.OfficeId;
            contact.ModifiedBy = currentUser;
            _ = await _contactRepository.UpdateByIdAsync(contact);
        }

        if (p.Owner2Id is { } owner2Id && owner2Id != Guid.Empty)
        {
            var contact = await _contactRepository.GetContactByIdsAsync(owner2Id, p.OrganizationId);
            if (contact == null)
                return;

            contact.OfficeId = p.OfficeId;
            contact.ModifiedBy = currentUser;
            _ = await _contactRepository.UpdateByIdAsync(contact);
        }

        if (p.Owner3Id != null && p.Owner3Id != Guid.Empty)
        {
            var contact = await _contactRepository.GetContactByIdsAsync(p.Owner3Id.Value, p.OrganizationId);
            if (contact == null)
                return;

            contact.OfficeId = p.OfficeId;
            contact.ModifiedBy = currentUser;
            _ = await _contactRepository.UpdateByIdAsync(contact);
        }
    }

    #region Listing Share
    /// <summary>
    /// Creates (or replaces) the property's listing share link. Good for 30 days. Only the token hash is stored; the token is returned once.
    /// Used by both the property page and the partner page.
    /// </summary>
    public async Task<(PropertyListingShare Share, string Token)> CreateListingShareLinkAsync(Guid propertyId, Guid organizationId)
    {
        var token = ShareToken.Generate();
        var tokenHash = ShareToken.ComputeSha256Hex(token);

        var share = new PropertyListingShare
        {
            ShareId = Guid.NewGuid(),
            PropertyId = propertyId,
            OrganizationId = organizationId,
            TokenHash = tokenHash,
            ExpiresOn = DateTimeOffset.UtcNow.AddDays(30)
        };

        var created = await _propertyRepository.UpsertPropertyListingShareByPropertyIdAsync(share);
        return (created, token);
    }
    #endregion

    #region Update
    /// <summary>
    /// Saves the property. When it moves to another office, its owner contacts move with it.
    /// </summary>
    public async Task<Property> UpdatePropertyAsync(Property property, Property existingProperty, Guid currentUser)
    {
        if (existingProperty.OfficeId != property.OfficeId)
            await UpdatePropertyOfficeAsync(property, currentUser);

        return await _propertyRepository.UpdateByIdAsync(property);
    }

    /// <summary>
    /// The office's default monthly utility allowance for a property of this type and size; null when the office isn't found.
    /// </summary>
    public async Task<decimal?> GetDefaultMonthlyUtilityAllowanceAsync(Guid organizationId, int officeId, PropertyType propertyType, int bedrooms)
    {
        var office = await _organizationRepository.GetOfficeByIdAsync(officeId, organizationId);
        return office == null ? null : UtilityAllowanceDefault.ForProperty(office, propertyType, bedrooms);
    }
    #endregion

    #region External Agreement
    /// <summary>
    /// Saves the owner agreement a partner sent with a property: downloads the agreement file (when a URL is given), then creates
    /// the agreement with the standard defaults or updates only the fields that were sent. Returns the download error, if any;
    /// a save failure is thrown for the caller to report.
    /// </summary>
    public async Task<string?> SaveExternalPropertyAgreementAsync(Property property, ExternalPropertyAgreementValues values)
    {
        if (!values.HasAny)
            return null;

        string? agreementPath = null;
        if (!string.IsNullOrWhiteSpace(values.OwnerAgreementUrl))
        {
            var office = await _organizationRepository.GetOfficeByIdAsync(property.OfficeId, property.OrganizationId);
            var (storedPath, downloadError) = await _fileUrlImporter.DownloadAndSavePropertyAgreementAsync(property.OrganizationId, office?.Name, values.OwnerAgreementUrl);
            if (downloadError != null || string.IsNullOrWhiteSpace(storedPath))
                return downloadError ?? "ownerAgreement Unable to download file";
            agreementPath = storedPath;
        }

        var existing = await _propertyRepository.GetPropertyAgreementByPropertyIdAsync(property.PropertyId);
        if (existing == null)
        {
            await _propertyRepository.CreatePropertyAgreementAsync(new PropertyAgreement
            {
                PropertyId = property.PropertyId,
                OrganizationId = property.OrganizationId,
                OfficeId = property.OfficeId,
                AgreementPath = agreementPath,
                ManagementFeeType = values.AgreementType.HasValue ? (ManagementFeeType)values.AgreementType.Value : ManagementFeeType.FlatRate,
                FlatRateAmount = values.AgreementOwnerFlatRate ?? 0m,
                Markup = 25,
                RevenueSplitOwner = values.AgreementOwnerSplit ?? 75m,
                RevenueSplitOffice = values.AgreementOfficeSplit ?? 25m,
                WorkingCapitalBalance = 0m,
                LinenAndTowelFee = 0m,
                IsMonthly = false,
                HourlyLaborCost = 0m,
                OwnerPaymentType = OwnerPaymentType.Ach,
                AgreementLines = new List<AgreementLine>()
            });
            return null;
        }

        if (values.AgreementType.HasValue)
            existing.ManagementFeeType = (ManagementFeeType)values.AgreementType.Value;
        if (values.AgreementOwnerFlatRate.HasValue)
            existing.FlatRateAmount = values.AgreementOwnerFlatRate.Value;
        if (values.AgreementOwnerSplit.HasValue)
            existing.RevenueSplitOwner = values.AgreementOwnerSplit.Value;
        if (values.AgreementOfficeSplit.HasValue)
            existing.RevenueSplitOffice = values.AgreementOfficeSplit.Value;
        if (!string.IsNullOrWhiteSpace(agreementPath))
            existing.AgreementPath = agreementPath;

        await _propertyRepository.UpdatePropertyAgreementByPropertyIdAsync(existing);
        return null;
    }
    #endregion
}
