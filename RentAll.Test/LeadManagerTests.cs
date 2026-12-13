using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RentAll.Domain.Enums;
using RentAll.Domain.Helpers;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Leads;

namespace RentAll.Test;

/// <summary>
/// LeadManager: owner form share links, the public owner form (token lookup and save), inventory upsert and external lead intake.
/// </summary>
public class LeadManagerTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid CurrentUser = Guid.NewGuid();
    private const int OfficeId = 9;

    private readonly Mock<ILeadRepository> _leadRepository = new();
    private readonly Mock<IOrganizationRepository> _organizationRepository = new();
    private readonly Mock<IExternalApiKeyService> _externalApiKeyService = new();
    private readonly Mock<IPropertyUploadLogManager> _propertyUploadLogManager = new();

    public LeadManagerTests()
    {
        _organizationRepository.Setup(r => r.GetOrganizationByIdAsync(OrganizationId)).ReturnsAsync(new Organization { OrganizationId = OrganizationId, SuffixKeyName = "chbo" });
        _externalApiKeyService.Setup(s => s.IsApiKeyValidAsync("good", "external-lead-api-key--chbo", It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _organizationRepository.Setup(r => r.GetOfficeByIdAsync(OfficeId, OrganizationId)).ReturnsAsync(new Office { OfficeId = OfficeId });
        _leadRepository.Setup(r => r.UpsertOwnerFormShareByOwnerIdAsync(It.IsAny<LeadOwnerFormShare>())).ReturnsAsync((LeadOwnerFormShare share) => share);
        _leadRepository.Setup(r => r.UpdateOwnerByIdAsync(It.IsAny<LeadOwner>())).ReturnsAsync((LeadOwner owner) => owner);
        _leadRepository.Setup(r => r.CreateOwnerInventoryInformationAsync(It.IsAny<OwnerInventoryInformation>())).ReturnsAsync((OwnerInventoryInformation info) => info);
        _leadRepository.Setup(r => r.UpdateOwnerInventoryInformationByIdAsync(It.IsAny<OwnerInventoryInformation>())).ReturnsAsync((OwnerInventoryInformation info) => info);
    }

    #region Share Link

    [Fact]
    public async Task CreateOwnerFormShareLink_StoresOnlyTheHashForFourteenDays()
    {
        var (share, token) = await CreateManager().CreateOwnerFormShareLinkAsync(44, OrganizationId);

        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.Equal(ShareToken.ComputeSha256Hex(token), share.TokenHash);
        Assert.Equal(44, share.OwnerId);
        Assert.Equal(OrganizationId, share.OrganizationId);
        Assert.InRange(share.ExpiresOn, DateTimeOffset.UtcNow.AddDays(13.9), DateTimeOffset.UtcNow.AddDays(14.1));
    }

    #endregion

    #region Owner Form Token

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("​﻿")]
    public async Task OwnerFormToken_MissingToken(string? token)
    {
        var (share, owner, tokenMissing) = await CreateManager().GetOwnerFromFormTokenAsync(token);

        Assert.Null(share);
        Assert.Null(owner);
        Assert.True(tokenMissing);
    }

    [Fact]
    public async Task OwnerFormToken_CleansPastedTokenBeforeHashing()
    {
        var share = new LeadOwnerFormShare { OwnerId = 44, OrganizationId = OrganizationId };
        var owner = new LeadOwner { OwnerId = 44, OrganizationId = OrganizationId };
        _leadRepository.Setup(r => r.GetOwnerFormShareByTokenHashAsync(ShareToken.ComputeSha256Hex("abc-def"))).ReturnsAsync(share);
        _leadRepository.Setup(r => r.GetOwnerByIdAsync(44)).ReturnsAsync(owner);

        var result = await CreateManager().GetOwnerFromFormTokenAsync(" abc​–def ");

        Assert.Same(share, result.Share);
        Assert.Same(owner, result.Owner);
        Assert.False(result.TokenMissing);
    }

    [Fact]
    public async Task OwnerFormToken_UnknownLink()
    {
        var (share, owner, tokenMissing) = await CreateManager().GetOwnerFromFormTokenAsync("not-a-real-token");

        Assert.Null(share);
        Assert.Null(owner);
        Assert.False(tokenMissing);
    }

    [Fact]
    public async Task OwnerFormToken_OwnerFromAnotherOrganizationIsRejected()
    {
        var share = new LeadOwnerFormShare { OwnerId = 44, OrganizationId = OrganizationId };
        _leadRepository.Setup(r => r.GetOwnerFormShareByTokenHashAsync(It.IsAny<string>())).ReturnsAsync(share);
        _leadRepository.Setup(r => r.GetOwnerByIdAsync(44)).ReturnsAsync(new LeadOwner { OwnerId = 44, OrganizationId = Guid.NewGuid() });

        var (resultShare, owner, _) = await CreateManager().GetOwnerFromFormTokenAsync("token");

        Assert.Same(share, resultShare);
        Assert.Null(owner);
    }

    #endregion

    #region Save Owner Form

    [Fact]
    public async Task SaveOwnerForm_CreatesInventoryTheFirstTime()
    {
        var owner = new LeadOwner { OwnerId = 44, OrganizationId = OrganizationId };

        var (_, inventory) = await CreateManager().SaveOwnerFormAsync(owner, info => info.KeyCount = "3", CurrentUser);

        Assert.Equal(44, inventory.OwnerId);
        Assert.Equal(OrganizationId, inventory.OrganizationId);
        Assert.True(inventory.IsActive);
        Assert.Equal(CurrentUser, inventory.CreatedBy);
        Assert.Equal("3", inventory.KeyCount);
        _leadRepository.Verify(r => r.UpdateOwnerByIdAsync(owner), Times.Once);
        _leadRepository.Verify(r => r.CreateOwnerInventoryInformationAsync(It.IsAny<OwnerInventoryInformation>()), Times.Once);
    }

    [Fact]
    public async Task SaveOwnerForm_UpdatesExistingInventory()
    {
        var owner = new LeadOwner { OwnerId = 44, OrganizationId = OrganizationId };
        var existing = new OwnerInventoryInformation { OwnerId = 44, OrganizationId = OrganizationId, KeyCount = "1" };
        _leadRepository.Setup(r => r.GetOwnerInventoryInformationByOwnerIdAsync(44, OrganizationId)).ReturnsAsync(existing);

        var (_, inventory) = await CreateManager().SaveOwnerFormAsync(owner, info => info.KeyCount = "3", CurrentUser);

        Assert.Same(existing, inventory);
        Assert.Equal("3", existing.KeyCount);
        Assert.Equal(CurrentUser, existing.ModifiedBy);
        _leadRepository.Verify(r => r.CreateOwnerInventoryInformationAsync(It.IsAny<OwnerInventoryInformation>()), Times.Never);
    }

    [Fact]
    public async Task UpsertOwnerInventoryInformation_CreateOrUpdate()
    {
        var info = new OwnerInventoryInformation { OwnerId = 44, OrganizationId = OrganizationId };
        var manager = CreateManager();

        await manager.UpsertOwnerInventoryInformationAsync(info, 44, OrganizationId);
        _leadRepository.Verify(r => r.CreateOwnerInventoryInformationAsync(info), Times.Once);

        _leadRepository.Setup(r => r.GetOwnerInventoryInformationByOwnerIdAsync(44, OrganizationId)).ReturnsAsync(new OwnerInventoryInformation());
        await manager.UpsertOwnerInventoryInformationAsync(info, 44, OrganizationId);
        _leadRepository.Verify(r => r.UpdateOwnerInventoryInformationByIdAsync(info), Times.Once);
    }

    #endregion

    #region External Leads

    [Fact]
    public async Task ExternalLead_UnknownOrganization()
    {
        var lead = new LeadGeneral { OrganizationId = Guid.NewGuid(), OfficeId = OfficeId };

        Assert.Equal(ExternalIntakeStatus.InvalidOrganization, await CreateManager().CreateExternalGeneralLeadAsync(lead, "good"));
    }

    [Fact]
    public async Task ExternalLead_WrongApiKey()
    {
        var lead = new LeadGeneral { OrganizationId = OrganizationId, OfficeId = OfficeId };

        Assert.Equal(ExternalIntakeStatus.InvalidApiKey, await CreateManager().CreateExternalGeneralLeadAsync(lead, "bad"));
        _leadRepository.Verify(r => r.CreateGeneralAsync(It.IsAny<LeadGeneral>()), Times.Never);
    }

    [Fact]
    public async Task ExternalLead_OfficeNotInOrganization()
    {
        var lead = new LeadGeneral { OrganizationId = OrganizationId, OfficeId = 1 };

        Assert.Equal(ExternalIntakeStatus.InvalidOffice, await CreateManager().CreateExternalGeneralLeadAsync(lead, "good"));
    }

    [Fact]
    public async Task ExternalLead_IsSaved()
    {
        var lead = new LeadGeneral { OrganizationId = OrganizationId, OfficeId = OfficeId };

        Assert.Equal(ExternalIntakeStatus.Saved, await CreateManager().CreateExternalGeneralLeadAsync(lead, "good"));
        _leadRepository.Verify(r => r.CreateGeneralAsync(lead), Times.Once);
    }

    [Fact]
    public async Task ExternalOwnerLead_IsSaved()
    {
        var lead = new LeadOwner { OrganizationId = OrganizationId, OfficeId = OfficeId };

        Assert.Equal(ExternalIntakeStatus.Saved, await CreateManager().CreateExternalOwnerLeadAsync(lead, "good"));
        _leadRepository.Verify(r => r.CreateOwnerAsync(lead), Times.Once);
    }

    [Fact]
    public async Task ExternalLead_SaveFailureIsLogged()
    {
        _leadRepository.Setup(r => r.CreateGeneralAsync(It.IsAny<LeadGeneral>())).ThrowsAsync(new Exception("duplicate key"));
        var lead = new LeadGeneral { OrganizationId = OrganizationId, OfficeId = OfficeId };

        Assert.Equal(ExternalIntakeStatus.SaveFailed, await CreateManager().CreateExternalGeneralLeadAsync(lead, "good"));
        _propertyUploadLogManager.Verify(m => m.LogExternalSaveFailureAsync(OrganizationId, OfficeId, null, null, "LeadCreate", "POST /leads/external", "duplicate key", It.IsAny<int>()), Times.Once);
    }

    #endregion

    #region Private Helpers

    private LeadManager CreateManager()
    {
        return new LeadManager(_leadRepository.Object, _organizationRepository.Object, _externalApiKeyService.Object, _propertyUploadLogManager.Object, NullLogger<LeadManager>.Instance);
    }

    #endregion
}
