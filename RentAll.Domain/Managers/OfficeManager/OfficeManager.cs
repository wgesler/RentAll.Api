using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Auth;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Common;

namespace RentAll.Domain.Managers;

/// <summary>
/// Offices: the main office (and what every new organization needs with it) and the office logo's public copy.
/// </summary>
public class OfficeManager : IOfficeManager
{
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IUserRepository _userRepository;
    private readonly IContactRepository _contactRepository;
    private readonly IContactManager _contactManager;
    private readonly IAccountingManager _accountingManager;
    private readonly IFileAttachmentHelper _fileAttachmentHelper;
    private readonly IFileService _fileService;
    private readonly IPasswordHasher _passwordHasher;

    public OfficeManager(IOrganizationRepository organizationRepository, IUserRepository userRepository, IContactRepository contactRepository, IContactManager contactManager, IAccountingManager accountingManager, IFileAttachmentHelper fileAttachmentHelper, IFileService fileService, IPasswordHasher passwordHasher)
    {
        _organizationRepository = organizationRepository;
        _userRepository = userRepository;
        _contactRepository = contactRepository;
        _contactManager = contactManager;
        _accountingManager = accountingManager;
        _fileAttachmentHelper = fileAttachmentHelper;
        _fileService = fileService;
        _passwordHasher = passwordHasher;
    }

    #region New Organization
    /// <summary>
    /// Every new organization gets a main office (named for its city, with the logo if one was uploaded), that office's
    /// cost codes and a default admin; a Partner organization also gets a default vendor contact for itself.
    /// </summary>
    public async Task CreateMainOfficeForNewOrganizationAsync(Organization organization, FileDetails? fileDetails, string adminPassword, Guid currentUser)
    {
        var cityName = string.IsNullOrWhiteSpace(organization.City) ? "Main" : organization.City.Trim();
        var office = new Office
        {
            OrganizationId = organization.OrganizationId,
            OfficeCode = cityName.ToUpperInvariant(),
            Name = cityName,
            Address1 = organization.Address1,
            Address2 = organization.Address2,
            Suite = organization.Suite,
            City = organization.City,
            State = organization.State,
            Zip = organization.Zip,
            Phone = organization.Phone,
            Fax = organization.Fax,
            Website = organization.Website,
            IsInternational = organization.IsInternational,
            IsActive = organization.IsActive
        };

        office.LogoPath = await _fileAttachmentHelper.SaveImageIfPresentAsync(organization.OrganizationId, cityName, fileDetails, ImageType.Logos);

        // For every new organization, create a default office
        var createdOffice = await _organizationRepository.CreateAsync(office);

        // If this is a Partner organization, create a default vendor
        if (organization.OrganizationType == OrganizationType.Partner)
            await CreateDefaultVendorContactAsync(organization, createdOffice, currentUser);

        // Create cost codes for this fofice
        await _accountingManager.CreateDefaultCostCodeAsync(createdOffice.OrganizationId, createdOffice.OfficeId);

        // Create a new admin/user for this organizaiton
        var adminType = organization.OrganizationType == OrganizationType.Partner ? RoleType.PartnerAdmin : RoleType.Admin;
        await _userRepository.AddDefaultAdminAsync(createdOffice.OrganizationId, createdOffice.OfficeId, organization.Phone, adminType, _passwordHasher.HashPassword(adminPassword), currentUser);
    }

    private async Task CreateDefaultVendorContactAsync(Organization organization, Office office, Guid currentUser)
    {
        var companyName = string.IsNullOrWhiteSpace(organization.Name) ? "Main" : organization.Name.Trim();
        var displayName = companyName.Length <= 10 ? companyName : companyName[..10];
        var email = !string.IsNullOrWhiteSpace(organization.ContactEmail) ? organization.ContactEmail.Trim() : $"admin@{(organization.Domain ?? string.Empty).Trim()}";
        var address2 = string.Join(" ", new[] { organization.Address2, organization.Suite }.Where(value => !string.IsNullOrWhiteSpace(value))).Trim();
        var firstName = (organization.ContactName ?? string.Empty).Trim();
        var code = await _contactManager.GenerateContactCodeAsync(organization.OrganizationId, (int)EntityType.Vendor);
        await _contactRepository.CreateAsync(new Contact
        {
            OrganizationId = organization.OrganizationId,
            OfficeId = office.OfficeId,
            OfficeAccess = new List<int> { office.OfficeId },
            ContactCode = code,
            EntityType = EntityType.Vendor,
            VendorType = VendorType.Company,
            CompanyName = companyName,
            CompanyEmail = email,
            DisplayName = displayName,
            FirstName = firstName.Length <= 100 ? firstName : firstName[..100],
            Address1 = organization.Address1,
            Address2 = string.IsNullOrWhiteSpace(address2) ? null : (address2.Length <= 100 ? address2 : address2[..100]),
            City = organization.City,
            State = organization.State,
            Zip = organization.Zip,
            Phone = organization.Phone,
            Email = email,
            Markup = 0,
            IsInternational = organization.IsInternational,
            IsActive = true,
            CreatedBy = currentUser
        });
    }
    #endregion

    #region Public Logo
    /// <summary>
    /// Keeps the office logo's public copy (used in emails and public pages) in step: the uploaded logo, else the stored one;
    /// no logo removes the public copy.
    /// </summary>
    public async Task SyncPublicOfficeLogoAsync(
        Guid organizationId,
        string? officeName,
        string? logoPath,
        FileDetails? uploadedFile)
    {
        var content = TryGetUploadedLogoBytes(uploadedFile, out var contentType);
        if (content == null && !string.IsNullOrWhiteSpace(logoPath))
        {
            var stored = await _fileService.GetImageDetailsAsync(organizationId, officeName, logoPath, ImageType.Logos);
            content = TryGetUploadedLogoBytes(stored, out contentType);
        }

        if (content == null || content.Length == 0)
        {
            await _fileService.DeletePublicOfficeLogoAsync(organizationId, officeName);
            return;
        }

        await using var stream = new MemoryStream(content);
        await _fileService.SavePublicOfficeLogoAsync(organizationId, officeName, stream, contentType);
    }

    private static byte[]? TryGetUploadedLogoBytes(FileDetails? fileDetails, out string contentType)
    {
        contentType = "image/png";
        if (fileDetails == null)
            return null;

        if (!string.IsNullOrWhiteSpace(fileDetails.ContentType))
            contentType = fileDetails.ContentType.Trim();

        var raw = !string.IsNullOrWhiteSpace(fileDetails.File)
            ? fileDetails.File
            : fileDetails.DataUrl;
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        try
        {
            if (raw.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                var comma = raw.IndexOf(',');
                if (comma < 0 || comma == raw.Length - 1)
                    return null;
                return Convert.FromBase64String(raw[(comma + 1)..]);
            }

            return Convert.FromBase64String(raw);
        }
        catch (FormatException)
        {
            return null;
        }
    }
    #endregion
}
