using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;

namespace RentAll.Test;

/// <summary>
/// TicketManager: the external ticket intake and syncing ticket images after a save.
/// </summary>
public class TicketManagerTests
{
    private static readonly Guid OrganizationId = Guid.NewGuid();
    private static readonly Guid CurrentUser = Guid.NewGuid();
    private const int OfficeId = 9;
    private const string SecretName = "external-ticket-api-key--chbo";

    private readonly Mock<ITicketRepository> _ticketRepository = new();
    private readonly Mock<IFileService> _fileService = new();
    private readonly Mock<IOrganizationRepository> _organizationRepository = new();
    private readonly Mock<IOrganizationManager> _organizationManager = new();
    private readonly Mock<IExternalApiKeyService> _externalApiKeyService = new();
    private readonly Mock<IPropertyUploadLogManager> _propertyUploadLogManager = new();

    public TicketManagerTests()
    {
        _organizationRepository.Setup(r => r.GetOrganizationByIdAsync(OrganizationId)).ReturnsAsync(new Organization { OrganizationId = OrganizationId, SuffixKeyName = "chbo" });
        _externalApiKeyService.Setup(s => s.IsApiKeyValidAsync("good", SecretName, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _organizationRepository.Setup(r => r.GetOfficeByIdAsync(OfficeId, OrganizationId)).ReturnsAsync(new Office { OfficeId = OfficeId, Name = "Denver" });
        _organizationManager.Setup(m => m.GenerateEntityCodeAsync(OrganizationId, EntityType.Ticket)).ReturnsAsync("T-000000042");
    }

    #region External Ticket

    [Fact]
    public async Task ExternalTicket_UnknownOrganization()
    {
        var ticket = new Ticket { OrganizationId = Guid.NewGuid(), OfficeId = OfficeId };

        Assert.Equal(ExternalIntakeStatus.InvalidOrganization, await CreateManager().CreateExternalTicketAsync(ticket, "good"));
    }

    [Fact]
    public async Task ExternalTicket_WrongApiKey()
    {
        var ticket = new Ticket { OrganizationId = OrganizationId, OfficeId = OfficeId };

        Assert.Equal(ExternalIntakeStatus.InvalidApiKey, await CreateManager().CreateExternalTicketAsync(ticket, "bad"));
        _ticketRepository.Verify(r => r.CreateTicketAsync(It.IsAny<Ticket>()), Times.Never);
    }

    [Fact]
    public async Task ExternalTicket_OfficeNotInOrganization()
    {
        var ticket = new Ticket { OrganizationId = OrganizationId, OfficeId = 1 };

        Assert.Equal(ExternalIntakeStatus.InvalidOffice, await CreateManager().CreateExternalTicketAsync(ticket, "good"));
    }

    [Fact]
    public async Task ExternalTicket_GetsCodeAndIsSaved()
    {
        var ticket = new Ticket { OrganizationId = OrganizationId, OfficeId = OfficeId };

        var status = await CreateManager().CreateExternalTicketAsync(ticket, "good");

        Assert.Equal(ExternalIntakeStatus.Saved, status);
        Assert.Equal("T-000000042", ticket.TicketCode);
        _ticketRepository.Verify(r => r.CreateTicketAsync(ticket), Times.Once);
    }

    [Fact]
    public async Task ExternalTicket_SaveFailureIsLogged()
    {
        _ticketRepository.Setup(r => r.CreateTicketAsync(It.IsAny<Ticket>())).ThrowsAsync(new Exception("outer", new Exception("inner reason")));
        var ticket = new Ticket { OrganizationId = OrganizationId, OfficeId = OfficeId };

        var status = await CreateManager().CreateExternalTicketAsync(ticket, "good");

        Assert.Equal(ExternalIntakeStatus.SaveFailed, status);
        _propertyUploadLogManager.Verify(m => m.LogExternalSaveFailureAsync(OrganizationId, OfficeId, null, null, "TicketCreate", "POST /ticket/external", "inner reason", It.IsAny<int>()), Times.Once);
    }

    #endregion

    #region Ticket Images

    [Fact]
    public async Task SyncTicketImages_AddsNewAndRemovesUnreferenced()
    {
        var ticketId = Guid.NewGuid();
        const string pathA = "org/Denver/ticketimage/a.png";
        const string pathB = "org/Denver/ticketimage/b.png";
        const string pathC = "org/Denver/ticketimage/c.png";
        const string pathD = "org/Denver/ticketimage/d.png";
        _ticketRepository.Setup(r => r.GetTicketImagesByTicketIdAsync(ticketId)).ReturnsAsync(new List<TicketImage> { new() { TicketId = ticketId, StoragePath = pathB }, new() { TicketId = ticketId, StoragePath = pathD } });
        var description = $"<img data-ticket-image-path=\"{pathA}\"><img data-ticket-image-path=\"{pathB}\">";
        var notes = new string?[] { $"<img data-ticket-image-path=\"{pathC}\">", null };

        await CreateManager().SyncTicketImagesAsync(OrganizationId, ticketId, OfficeId, description, notes, CurrentUser);

        _ticketRepository.Verify(r => r.AddTicketImageAsync(ticketId, pathA, CurrentUser), Times.Once);
        _ticketRepository.Verify(r => r.AddTicketImageAsync(ticketId, pathC, CurrentUser), Times.Once);
        _ticketRepository.Verify(r => r.AddTicketImageAsync(ticketId, pathB, It.IsAny<Guid>()), Times.Never);
        _ticketRepository.Verify(r => r.DeleteTicketImageByPathAsync(ticketId, pathD), Times.Once);
        _ticketRepository.Verify(r => r.DeleteTicketImageByPathAsync(ticketId, pathB), Times.Never);
        _fileService.Verify(f => f.DeleteImageAsync(OrganizationId, "Denver", pathD, ImageType.TicketImage), Times.Once);
        _fileService.Verify(f => f.DeleteImageAsync(It.IsAny<Guid>(), It.IsAny<string?>(), pathB, It.IsAny<ImageType>()), Times.Never);
    }

    [Fact]
    public async Task SyncTicketImages_WithoutOfficeRemovesRecordButNotFile()
    {
        var ticketId = Guid.NewGuid();
        _ticketRepository.Setup(r => r.GetTicketImagesByTicketIdAsync(ticketId)).ReturnsAsync(new List<TicketImage> { new() { TicketId = ticketId, StoragePath = "org/x/ticketimage/old.png" } });

        await CreateManager().SyncTicketImagesAsync(OrganizationId, ticketId, 77, "<p>no images</p>", Array.Empty<string?>(), CurrentUser);

        _ticketRepository.Verify(r => r.DeleteTicketImageByPathAsync(ticketId, "org/x/ticketimage/old.png"), Times.Once);
        _fileService.Verify(f => f.DeleteImageAsync(It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<ImageType>()), Times.Never);
    }

    #endregion

    #region Private Helpers

    private TicketManager CreateManager()
    {
        return new TicketManager(_ticketRepository.Object, _fileService.Object, _organizationRepository.Object, _organizationManager.Object, _externalApiKeyService.Object, _propertyUploadLogManager.Object, NullLogger<TicketManager>.Instance);
    }

    #endregion
}
