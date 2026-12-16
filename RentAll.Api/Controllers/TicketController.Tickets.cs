using RentAll.Api.Dtos.Tickets.Tickets;
using RentAll.Domain.Helpers;

namespace RentAll.Api.Controllers;

public partial class TicketController
{
    #region Get
    [HttpGet]
    public async Task<IActionResult> GetAllTickets()
    {
        try
        {
            var records = await _ticketRepository.GetTicketsByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
            var response = records.Where(CanAccessTicket).Select(o => new TicketResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting tickets");
            return ServerError("An error occurred while retrieving tickets");
        }
    }

    [HttpGet("property/{propertyId:guid}")]
    public async Task<IActionResult> GetTicketsByPropertyId(Guid propertyId)
    {
        if (propertyId == Guid.Empty)
            return BadRequest("PropertyId is required");

        try
        {
            var records = await _ticketRepository.GetTicketsByPropertyIdAsync(propertyId, CurrentOrganizationId, CurrentOfficeAccess);
            var response = records.Where(CanAccessTicket).Select(o => new TicketResponseDto(o));
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting tickets for property: {PropertyId}", propertyId);
            return ServerError("An error occurred while retrieving tickets");
        }
    }

    [HttpGet("{ticketId:guid}")]
    public async Task<IActionResult> GetTicketById(Guid ticketId)
    {
        if (ticketId == Guid.Empty)
            return BadRequest("TicketId is required");

        try
        {
            var record = await _ticketRepository.GetTicketByIdAsync(ticketId, CurrentOrganizationId);
            if (record == null || !CanAccessTicket(record))
                return NotFound("Ticket record not found");

            return Ok(new TicketResponseDto(record));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting ticket by ID: {TicketId}", ticketId);
            return ServerError("An error occurred while retrieving the ticket");
        }
    }
    #endregion

    #region Post
    [HttpPost]
    public async Task<IActionResult> CreateTicket([FromBody] CreateTicketDto dto)
    {
        if (dto == null)
            return BadRequest("Ticket data is required");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        try
        {
            // Get a new Contact code
            var code = await _organizationManager.GenerateEntityCodeAsync(dto.OrganizationId, EntityType.Ticket);
            dto.Description = TicketHtml.PrepareForSave(dto.Description);
            if (dto.Notes != null)
            {
                foreach (var note in dto.Notes)
                    note.Note = TicketHtml.PrepareForSave(note.Note);
            }
            var ticket = dto.ToModel(code, CurrentUser);

            var created = await _ticketRepository.CreateTicketAsync(ticket);
            await _ticketManager.SyncTicketImagesAsync(
                CurrentOrganizationId,
                created.TicketId,
                created.OfficeId,
                created.Description,
                (created.Notes ?? []).Select(note => note.Note),
                CurrentUser);
            return Ok(new TicketResponseDto(created));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating ticket");
            return ServerError("An error occurred while creating the ticket");
        }
    }
    #endregion

    #region Put
    [HttpPut]
    public async Task<IActionResult> UpdateTicket([FromBody] UpdateTicketDto dto)
    {
        if (dto == null)
            return BadRequest("Ticket data is required");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data");

        try
        {
            if (!await CanChangeTicketAsync(dto.TicketId))
                return NotFound("Ticket record not found");

            dto.Description = TicketHtml.PrepareForSave(dto.Description);
            if (dto.Notes != null)
            {
                foreach (var note in dto.Notes)
                    note.Note = TicketHtml.PrepareForSave(note.Note);
            }
            var ticket = dto.ToModel(CurrentUser);
            var updated = await _ticketRepository.UpdateTicketAsync(ticket);
            await _ticketManager.SyncTicketImagesAsync(
                CurrentOrganizationId,
                updated.TicketId,
                updated.OfficeId,
                updated.Description,
                (updated.Notes ?? []).Select(note => note.Note),
                CurrentUser);
            await _emailManager.AlertTicketListeners(updated);
            return Ok(new TicketResponseDto(updated));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating ticket: {TicketId}", dto.TicketId);
            return ServerError("An error occurred while updating the ticket");
        }
    }
    #endregion

    #region Delete
    [HttpDelete("{ticketId:guid}")]
    public async Task<IActionResult> DeleteTicketByIdAsync(Guid ticketId)
    {
        if (ticketId == Guid.Empty)
            return BadRequest("TicketId is required");

        try
        {
            if (!await CanChangeTicketAsync(ticketId))
                return NotFound("Ticket record not found");

            await _ticketRepository.DeleteTicketByIdAsync(ticketId, CurrentOrganizationId, CurrentUser);
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting ticket: {TicketId}", ticketId);
            return ServerError("An error occurred while deleting the ticket");
        }
    }
    #endregion

    #region Private Methods
    private bool CanAccessTicket(Ticket ticket)
        => !TicketAccess.SeesOnlyOwnTickets(CurrentUserGroups) || TicketAccess.IsOwnTicket(ticket, CurrentUser);

    private async Task<bool> CanChangeTicketAsync(Guid ticketId)
    {
        if (!TicketAccess.SeesOnlyOwnTickets(CurrentUserGroups))
            return true;

        var existing = await _ticketRepository.GetTicketByIdAsync(ticketId, CurrentOrganizationId);
        return existing != null && CanAccessTicket(existing);
    }
    #endregion
}
