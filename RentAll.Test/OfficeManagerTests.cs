using Moq;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Auth;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Common;

namespace RentAll.Test;

/// <summary>
/// OfficeManager: what a new organization gets (main office, cost codes, admin, partner vendor) and the office logo's public copy.
/// </summary>
public class OfficeManagerTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid CurrentUser = Guid.NewGuid();
    private const string AdminPassword = "Test-Password-1";

    private readonly Mock<IOrganizationRepository> _organizationRepository = new();
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IContactRepository> _contactRepository = new();
    private readonly Mock<IContactManager> _contactManager = new();
    private readonly Mock<IAccountingManager> _accountingManager = new();
    private readonly Mock<IFileAttachmentHelper> _fileAttachmentHelper = new();
    private readonly Mock<IFileService> _fileService = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private Office? _createdOffice;

    public OfficeManagerTests()
    {
        _organizationRepository.Setup(r => r.CreateAsync(It.IsAny<Office>())).ReturnsAsync((Office office) => { office.OfficeId = 12; _createdOffice = office; return office; });
        _contactManager.Setup(m => m.GenerateContactCodeAsync(OrganizationId, (int)EntityType.Vendor)).ReturnsAsync("CV-000000001");
        _passwordHasher.Setup(h => h.HashPassword(AdminPassword)).Returns("hashed");
    }

    #region New Organization

    [Fact]
    public async Task NewOrganization_GetsMainOfficeCostCodesAndAdmin()
    {
        var logo = new FileDetails { FileName = "logo.png" };
        _fileAttachmentHelper.Setup(h => h.SaveImageIfPresentAsync(OrganizationId, "Denver", logo, ImageType.Logos, It.IsAny<string?>())).ReturnsAsync("org/Denver/logos/logo.png");
        var organization = new Organization { OrganizationId = OrganizationId, OrganizationType = OrganizationType.PropertyManagement, City = " Denver ", Phone = "303-555-0100", IsActive = true };

        await CreateManager().CreateMainOfficeForNewOrganizationAsync(organization, logo, AdminPassword, CurrentUser);

        Assert.NotNull(_createdOffice);
        Assert.Equal("Denver", _createdOffice!.Name);
        Assert.Equal("DENVER", _createdOffice.OfficeCode);
        Assert.Equal("org/Denver/logos/logo.png", _createdOffice.LogoPath);
        _accountingManager.Verify(m => m.CreateDefaultCostCodeAsync(OrganizationId, 12), Times.Once);
        _userRepository.Verify(r => r.AddDefaultAdminAsync(OrganizationId, 12, "303-555-0100", RoleType.Admin, "hashed", CurrentUser), Times.Once);
        _contactRepository.Verify(r => r.CreateAsync(It.IsAny<Contact>()), Times.Never);
    }

    [Fact]
    public async Task NewOrganization_WithoutCityGetsMainOffice()
    {
        var organization = new Organization { OrganizationId = OrganizationId, OrganizationType = OrganizationType.PropertyManagement, City = null, Phone = "1" };

        await CreateManager().CreateMainOfficeForNewOrganizationAsync(organization, null, AdminPassword, CurrentUser);

        Assert.Equal("Main", _createdOffice!.Name);
        Assert.Equal("MAIN", _createdOffice.OfficeCode);
    }

    [Fact]
    public async Task PartnerOrganization_GetsVendorContactAndPartnerAdmin()
    {
        var organization = new Organization { OrganizationId = OrganizationId, OrganizationType = OrganizationType.Partner, Name = "Corporate Housing By Owner", City = "Austin", Domain = "chbo.com", ContactEmail = null, ContactName = "Eric", Phone = "512-555-0100" };

        await CreateManager().CreateMainOfficeForNewOrganizationAsync(organization, null, AdminPassword, CurrentUser);

        _contactRepository.Verify(r => r.CreateAsync(It.Is<Contact>(c =>
            c.EntityType == EntityType.Vendor
            && c.OfficeId == 12
            && c.ContactCode == "CV-000000001"
            && c.CompanyName == "Corporate Housing By Owner"
            && c.DisplayName == "Corporate "
            && c.Email == "admin@chbo.com"
            && c.FirstName == "Eric"
            && c.CreatedBy == CurrentUser)), Times.Once);
        _userRepository.Verify(r => r.AddDefaultAdminAsync(OrganizationId, 12, "512-555-0100", RoleType.PartnerAdmin, "hashed", CurrentUser), Times.Once);
    }

    #endregion

    #region Public Logo

    [Fact]
    public async Task PublicLogo_UploadedDataUrlIsSaved()
    {
        var savedLength = CaptureSavedLogoLength();
        var upload = new FileDetails { ContentType = "image/jpeg", DataUrl = "data:image/jpeg;base64,AQID" };

        await CreateManager().SyncPublicOfficeLogoAsync(OrganizationId, "Denver", null, upload);

        Assert.Equal(3, savedLength());
        _fileService.Verify(f => f.SavePublicOfficeLogoAsync(OrganizationId, "Denver", It.IsAny<Stream>(), "image/jpeg"), Times.Once);
        _fileService.Verify(f => f.DeletePublicOfficeLogoAsync(It.IsAny<Guid>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task PublicLogo_StoredLogoIsUsedWhenNothingUploaded()
    {
        var savedLength = CaptureSavedLogoLength();
        _fileService.Setup(f => f.GetImageDetailsAsync(OrganizationId, "Denver", "org/Denver/logos/logo.png", ImageType.Logos)).ReturnsAsync(new FileDetails { File = "AQIDBA==" });

        await CreateManager().SyncPublicOfficeLogoAsync(OrganizationId, "Denver", "org/Denver/logos/logo.png", null);

        Assert.Equal(4, savedLength());
        _fileService.Verify(f => f.SavePublicOfficeLogoAsync(OrganizationId, "Denver", It.IsAny<Stream>(), "image/png"), Times.Once);
    }

    [Fact]
    public async Task PublicLogo_NoLogoRemovesPublicCopy()
    {
        await CreateManager().SyncPublicOfficeLogoAsync(OrganizationId, "Denver", null, new FileDetails { File = "not base64!" });

        _fileService.Verify(f => f.DeletePublicOfficeLogoAsync(OrganizationId, "Denver"), Times.Once);
        _fileService.Verify(f => f.SavePublicOfficeLogoAsync(It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<Stream>(), It.IsAny<string>()), Times.Never);
    }

    #endregion

    #region Private Helpers

    // The manager disposes the stream after saving, so its length is read while the save is happening.
    private Func<long> CaptureSavedLogoLength()
    {
        long length = -1;
        _fileService.Setup(f => f.SavePublicOfficeLogoAsync(It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<Stream>(), It.IsAny<string>())).Callback((Guid organizationId, string? officeName, Stream content, string contentType) => length = content.Length).ReturnsAsync("public/logo");
        return () => length;
    }

    private OfficeManager CreateManager()
    {
        return new OfficeManager(_organizationRepository.Object, _userRepository.Object, _contactRepository.Object, _contactManager.Object, _accountingManager.Object, _fileAttachmentHelper.Object, _fileService.Object, _passwordHasher.Object);
    }

    #endregion
}
