using Microsoft.Extensions.Logging;
using RentAll.Domain.Constants;
using RentAll.Domain.Enums;
using RentAll.Domain.Helpers;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Models;

namespace RentAll.Domain.Managers;

public class TicketManager : ITicketManager
{
    private readonly ITicketRepository _ticketRepository;
    private readonly IFileService _fileService;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IOrganizationManager _organizationManager;
    private readonly IExternalApiKeyService _externalApiKeyService;
    private readonly IPropertyUploadLogManager _propertyUploadLogManager;
    private readonly ILogger<TicketManager> _logger;

    public TicketManager(ITicketRepository ticketRepository, IFileService fileService, IOrganizationRepository organizationRepository, IOrganizationManager organizationManager, IExternalApiKeyService externalApiKeyService, IPropertyUploadLogManager propertyUploadLogManager, ILogger<TicketManager> logger)
    {
        _ticketRepository = ticketRepository;
        _fileService = fileService;
        _organizationRepository = organizationRepository;
        _organizationManager = organizationManager;
        _externalApiKeyService = externalApiKeyService;
        _propertyUploadLogManager = propertyUploadLogManager;
        _logger = logger;
    }

    #region External Ticket
    /// <summary>
    /// The organization must exist, the API key must match the org's ticket key, and the office must belong to the org.
    /// Then the ticket gets its code and is saved. A save failure is logged to the upload log.
    /// </summary>
    public async Task<ExternalIntakeStatus> CreateExternalTicketAsync(Ticket ticket, string? apiKey)
    {
        var organization = await _organizationRepository.GetOrganizationByIdAsync(ticket.OrganizationId);
        if (organization == null)
            return ExternalIntakeStatus.InvalidOrganization;

        if (!await _externalApiKeyService.IsApiKeyValidAsync(apiKey, organization.GetExternalTicketKeyVaultSecretName()))
            return ExternalIntakeStatus.InvalidApiKey;

        try
        {
            var office = await _organizationRepository.GetOfficeByIdAsync(ticket.OfficeId, ticket.OrganizationId);
            if (office == null)
                return ExternalIntakeStatus.InvalidOffice;

            ticket.TicketCode = await _organizationManager.GenerateEntityCodeAsync(ticket.OrganizationId, EntityType.Ticket);

            await _ticketRepository.CreateTicketAsync(ticket);
            return ExternalIntakeStatus.Saved;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating external ticket intake request");
            var saveError = ex.InnerException?.Message ?? ex.Message;
            if (string.IsNullOrWhiteSpace(saveError))
                saveError = "An error occurred while creating the ticket";
            await _propertyUploadLogManager.LogExternalSaveFailureAsync(ticket.OrganizationId, ticket.OfficeId, null, null, PropertyUploadLogEvents.TicketCreate, PropertyUploadLogOperations.CreateTicket, saveError);
            return ExternalIntakeStatus.SaveFailed;
        }
    }
    #endregion

    #region Ticket Images
    /// <summary>
    /// After a ticket is saved: images its description and notes now refer to are recorded, and images no longer referred to
    /// are removed (record and stored file).
    /// </summary>
    public async Task SyncTicketImagesAsync(Guid organizationId, Guid ticketId, int officeId, string? description, IEnumerable<string?> notes, Guid currentUser)
    {
        var referencedPaths = TicketHtml.ExtractImagePaths(description);
        foreach (var note in notes)
            referencedPaths.UnionWith(TicketHtml.ExtractImagePaths(note));

        var existing = await _ticketRepository.GetTicketImagesByTicketIdAsync(ticketId);
        var existingPaths = existing
            .Select(image => image.StoragePath)
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var path in referencedPaths.Where(path => !existingPaths.Contains(path)))
            await _ticketRepository.AddTicketImageAsync(ticketId, path, currentUser);

        var office = await _organizationRepository.GetOfficeByIdAsync(officeId, organizationId);
        foreach (var image in existing.Where(image => !referencedPaths.Contains(image.StoragePath)))
        {
            await _ticketRepository.DeleteTicketImageByPathAsync(ticketId, image.StoragePath);
            if (office != null && !string.IsNullOrWhiteSpace(image.StoragePath))
            {
                await _fileService.DeleteImageAsync(
                    organizationId,
                    office.Name,
                    image.StoragePath,
                    ImageType.TicketImage);
            }
        }
    }
    #endregion
}
