using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Leads;

namespace RentAll.Test;

/// <summary>
/// ContactManager external contacts: the lookup by externalRefNo then email, vendor upsert, documents, owner property links and owner leads.
/// </summary>
public class ContactManagerExternalTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid CurrentUser = Guid.NewGuid();
    private const int OfficeId = 9;

    private readonly Mock<IContactRepository> _contactRepository = new();
    private readonly Mock<ICommonRepository> _commonRepository = new();
    private readonly Mock<IOrganizationRepository> _organizationRepository = new();
    private readonly Mock<IFileUrlImporter> _fileUrlImporter = new();

    public ContactManagerExternalTests()
    {
        _contactRepository.Setup(r => r.GetContactsByExternalRefNoAsync(It.IsAny<Guid>(), It.IsAny<string>())).ReturnsAsync(new List<Contact>());
        _contactRepository.Setup(r => r.GetContactsByEmailAndEntityTypeAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<int>())).ReturnsAsync(new List<Contact>());
        _contactRepository.Setup(r => r.CreateAsync(It.IsAny<Contact>())).ReturnsAsync((Contact c) => { c.ContactId = Guid.NewGuid(); return c; });
        _contactRepository.Setup(r => r.UpdateByIdAsync(It.IsAny<Contact>())).ReturnsAsync((Contact c) => c);
        _commonRepository.Setup(r => r.GetNextCodeAsync(OrganizationId, It.IsAny<int>(), It.IsAny<string>())).ReturnsAsync(12);
    }

    #region Lookup

    [Fact]
    public async Task Find_ByExternalRefNoMatchesOnlyThatContactType()
    {
        var owner = new Contact { ContactId = Guid.NewGuid(), EntityType = EntityType.Owner };
        var tenant = new Contact { ContactId = Guid.NewGuid(), EntityType = EntityType.Tenant };
        _contactRepository.Setup(r => r.GetContactsByExternalRefNoAsync(OrganizationId, "X-1")).ReturnsAsync(new List<Contact> { owner, tenant });

        var (contact, error) = await CreateManager().FindExistingExternalContactAsync(new ExternalContact { ExternalRefNo = " X-1 ", Email = "o@x.com" }, EntityType.Owner, OrganizationId, OfficeId, "Owner1");

        Assert.Null(error);
        Assert.Same(owner, contact);
        _contactRepository.Verify(r => r.GetContactsByEmailAndEntityTypeAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Find_TwoMatchesByExternalRefNoIsAnError()
    {
        _contactRepository.Setup(r => r.GetContactsByExternalRefNoAsync(OrganizationId, "X-1")).ReturnsAsync(new List<Contact> { new() { EntityType = EntityType.Owner }, new() { EntityType = EntityType.Owner } });

        var (contact, error) = await CreateManager().FindExistingExternalContactAsync(new ExternalContact { ExternalRefNo = "X-1" }, EntityType.Owner, OrganizationId, OfficeId, "Owner1");

        Assert.Null(contact);
        Assert.Equal("Owner1.externalRefNo 'X-1' matches more than one Owner contact.", error);
    }

    [Fact]
    public async Task Find_FallsBackToEmail()
    {
        var match = new Contact { ContactId = Guid.NewGuid(), EntityType = EntityType.Owner };
        _contactRepository.Setup(r => r.GetContactsByEmailAndEntityTypeAsync(OrganizationId, "o@x.com", (int)EntityType.Owner)).ReturnsAsync(new List<Contact> { match });

        var (contact, error) = await CreateManager().FindExistingExternalContactAsync(new ExternalContact { ExternalRefNo = "unknown", Email = " o@x.com " }, EntityType.Owner, OrganizationId, OfficeId, "Owner1");

        Assert.Null(error);
        Assert.Same(match, contact);
    }

    [Fact]
    public async Task Find_TwoMatchesByEmailIsAnError()
    {
        _contactRepository.Setup(r => r.GetContactsByEmailAndEntityTypeAsync(OrganizationId, "o@x.com", (int)EntityType.Owner)).ReturnsAsync(new List<Contact> { new(), new() });

        var (contact, error) = await CreateManager().FindExistingExternalContactAsync(new ExternalContact { Email = "o@x.com" }, EntityType.Owner, OrganizationId, OfficeId, "Owner1");

        Assert.Null(contact);
        Assert.Equal("Owner1 email 'o@x.com' matches more than one Owner contact.", error);
    }

    [Fact]
    public async Task Find_NoRefNoAndNoEmailMeansCreateNew()
    {
        var (contact, error) = await CreateManager().FindExistingExternalContactAsync(new ExternalContact { Email = " " }, EntityType.Owner, OrganizationId, OfficeId, "Owner1");

        Assert.Null(contact);
        Assert.Null(error);
        _contactRepository.Verify(r => r.GetContactsByEmailAndEntityTypeAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<int>()), Times.Never);
    }

    #endregion

    #region Vendor Upsert

    [Fact]
    public async Task UpsertVendor_CreatesNewVendorWithCode()
    {
        var vendor = new ExternalContact { FirstName = "Eric", LastName = "Smith", Email = "eric@vendor.com", CompanyName = "Smith Co" };

        var (success, contactId, error) = await CreateManager().UpsertExternalVendorAsync(vendor, OrganizationId, OfficeId, CurrentUser);

        Assert.True(success);
        Assert.NotNull(contactId);
        Assert.Null(error);
        _commonRepository.Verify(r => r.GetNextCodeAsync(OrganizationId, (int)EntityType.Vendor, "Vendor"), Times.Once);
        _contactRepository.Verify(r => r.CreateAsync(It.Is<Contact>(c => c.EntityType == EntityType.Vendor && c.OfficeId == OfficeId && c.Email == "eric@vendor.com" && !string.IsNullOrEmpty(c.ContactCode))), Times.Once);
    }

    [Fact]
    public async Task UpsertVendor_UpdatesExistingVendor()
    {
        var existing = new Contact { ContactId = Guid.NewGuid(), OrganizationId = OrganizationId, OfficeId = 1, EntityType = EntityType.Vendor, Email = "eric@vendor.com" };
        _contactRepository.Setup(r => r.GetContactsByEmailAndEntityTypeAsync(OrganizationId, "eric@vendor.com", (int)EntityType.Vendor)).ReturnsAsync(new List<Contact> { existing });
        var vendor = new ExternalContact { FirstName = "Eric", LastName = "Smith", Email = "eric@vendor.com" };

        var (success, contactId, error) = await CreateManager().UpsertExternalVendorAsync(vendor, OrganizationId, OfficeId, CurrentUser);

        Assert.True(success);
        Assert.Equal(existing.ContactId, contactId);
        Assert.Equal(OfficeId, existing.OfficeId);
        Assert.Equal(CurrentUser, existing.ModifiedBy);
        _contactRepository.Verify(r => r.UpdateByIdAsync(existing), Times.Once);
        _contactRepository.Verify(r => r.CreateAsync(It.IsAny<Contact>()), Times.Never);
    }

    [Theory]
    [InlineData("N/A", null, null)]
    [InlineData("n/a ", "N/A", null)]
    [InlineData("Acme Inc", null, "Acme Inc")]
    [InlineData("Acme Inc", "N/A", null)]
    [InlineData("N/A", "Acme Inc", "Acme Inc")]
    public async Task UpsertReservationContact_ExistingTenant_DropsTheNotApplicableCompany(string savedCompany, string? sentCompany, string? expectedCompany)
    {
        var existing = new Contact { ContactId = Guid.NewGuid(), OrganizationId = OrganizationId, EntityType = EntityType.Tenant, Email = "ann@x.com", CompanyName = savedCompany, DisplayName = "N/A" };
        _contactRepository.Setup(r => r.GetContactsByEmailAndEntityTypeAsync(OrganizationId, "ann@x.com", (int)EntityType.Tenant)).ReturnsAsync(new List<Contact> { existing });
        var tenant = new ExternalContact { FirstName = "Ann", LastName = "Lee", Email = "ann@x.com", CompanyName = sentCompany };

        var (success, _, error) = await CreateManager().UpsertExternalReservationContactAsync(tenant, EntityType.Tenant, "contact", OrganizationId, OfficeId, CurrentUser);

        Assert.True(success);
        Assert.Null(error);
        Assert.Equal(expectedCompany, existing.CompanyName);
        Assert.Null(existing.DisplayName);
    }

    [Fact]
    public async Task UpsertReservationContact_NewTenant_DropsTheNotApplicableCompany()
    {
        var tenant = new ExternalContact { FirstName = "Ann", LastName = "Lee", Email = "ann@x.com", CompanyName = "N/A" };

        var (success, _, _) = await CreateManager().UpsertExternalReservationContactAsync(tenant, EntityType.Tenant, "contact", OrganizationId, OfficeId, CurrentUser);

        Assert.True(success);
        _contactRepository.Verify(r => r.CreateAsync(It.Is<Contact>(c => c.CompanyName == null && c.FirstName == "Ann")), Times.Once);
    }

    [Fact]
    public async Task UpsertVendor_DocumentDownloadFailureStopsTheSave()
    {
        _fileUrlImporter.Setup(f => f.DownloadAndSaveDocumentAsync(OrganizationId, It.IsAny<string?>(), "https://files/id.jpg", ImageType.OwnerDocuments, false)).ReturnsAsync(((string?)null, (string?)"returned 404"));
        var vendor = new ExternalContact { FirstName = "Eric", LastName = "Smith", Email = "eric@vendor.com", DocumentFront = "https://files/id.jpg" };

        var (success, contactId, error) = await CreateManager().UpsertExternalVendorAsync(vendor, OrganizationId, OfficeId, CurrentUser);

        Assert.False(success);
        Assert.Null(contactId);
        Assert.Equal("Vendor.documentFront returned 404", error);
        _contactRepository.Verify(r => r.CreateAsync(It.IsAny<Contact>()), Times.Never);
    }

    [Fact]
    public async Task UpsertVendor_SavedDocumentPathIsStored()
    {
        _fileUrlImporter.Setup(f => f.DownloadAndSaveDocumentAsync(OrganizationId, It.IsAny<string?>(), "https://files/w9.pdf", ImageType.W9Forms, true)).ReturnsAsync(((string?)"org/w9/w9.pdf", (string?)null));
        var vendor = new ExternalContact { FirstName = "Eric", LastName = "Smith", Email = "eric@vendor.com", W9 = "https://files/w9.pdf" };

        var (success, _, _) = await CreateManager().UpsertExternalVendorAsync(vendor, OrganizationId, OfficeId, CurrentUser);

        Assert.True(success);
        _contactRepository.Verify(r => r.CreateAsync(It.Is<Contact>(c => c.W9Path == "org/w9/w9.pdf")), Times.Once);
    }

    #endregion

    #region Owner Links

    [Fact]
    public async Task LinkPropertyToOwners_AddsCodeOnceToEachOwner()
    {
        var hasCode = new Contact { ContactId = Guid.NewGuid(), Properties = new List<string> { "p100" } };
        var needsCode = new Contact { ContactId = Guid.NewGuid(), Properties = new List<string> { "P200" } };
        var missing = Guid.NewGuid();
        _contactRepository.Setup(r => r.GetContactByIdsAsync(hasCode.ContactId, OrganizationId)).ReturnsAsync(hasCode);
        _contactRepository.Setup(r => r.GetContactByIdsAsync(needsCode.ContactId, OrganizationId)).ReturnsAsync(needsCode);

        await CreateManager().LinkPropertyToOwnersAsync(" P100 ", OrganizationId, CurrentUser, new Guid?[] { hasCode.ContactId, null, Guid.Empty, needsCode.ContactId, needsCode.ContactId, missing });

        Assert.Equal(new List<string> { "P200", "P100" }, needsCode.Properties);
        _contactRepository.Verify(r => r.UpdateByIdAsync(needsCode), Times.Once);
        _contactRepository.Verify(r => r.UpdateByIdAsync(hasCode), Times.Never);
    }

    [Fact]
    public async Task GetOwnerLeadContact_ByEmailLinksTheLead()
    {
        var contact = new Contact { ContactId = Guid.NewGuid(), OwnerLeadId = null };
        _contactRepository.Setup(r => r.GetContactByEmailAsync("owner@x.com", OrganizationId)).ReturnsAsync(contact);
        var owner = new LeadOwner { OwnerId = 44, OrganizationId = OrganizationId, OfficeId = 3, Email = " owner@x.com " };

        var result = await CreateManager().GetOwnerLeadContactAsync(owner);

        Assert.Same(contact, result);
        Assert.Equal(44, contact.OwnerLeadId);
        _contactRepository.Verify(r => r.UpdateByIdAsync(contact), Times.Once);
    }

    [Fact]
    public async Task GetOwnerLeadContact_WithoutEmailLooksUpByLead()
    {
        var contact = new Contact { ContactId = Guid.NewGuid() };
        _contactRepository.Setup(r => r.GetContactByLeadAsync(OrganizationId, "3", 44, "Ann", "Lee", "1 Main St")).ReturnsAsync(contact);
        var owner = new LeadOwner { OwnerId = 44, OrganizationId = OrganizationId, OfficeId = 3, FirstName = "Ann", LastName = "Lee", Address = "1 Main St" };

        var result = await CreateManager().GetOwnerLeadContactAsync(owner);

        Assert.Same(contact, result);
        _contactRepository.Verify(r => r.GetContactByEmailAsync(It.IsAny<string>(), It.IsAny<Guid>()), Times.Never);
    }

    #endregion

    #region Private Helpers

    private ContactManager CreateManager()
    {
        return new ContactManager(_contactRepository.Object, _commonRepository.Object, null!, null!, _organizationRepository.Object, null!, _fileUrlImporter.Object, NullLogger<ContactManager>.Instance);
    }

    #endregion
}
