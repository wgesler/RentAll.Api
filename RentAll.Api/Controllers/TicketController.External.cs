using Microsoft.AspNetCore.Authorization;
using RentAll.Api.Dtos.Tickets.Tickets;
using RentAll.Api.Services;
using System.Text.Json;

namespace RentAll.Api.Controllers;

public partial class TicketController
{
    #region Create
    [AllowAnonymous]
    [HttpPost("external")]
    public async Task<IActionResult> CreateExternalTicket([FromBody] JsonElement body)
    {
        var (parsed, dto, parseError) = CreateExternalTicketDto.TryParseFromBody(body);
        if (!parsed || dto == null)
            return BadRequest(parseError ?? "Invalid request data");

        var organization = await _organizationRepository.GetOrganizationByIdAsync(dto.OrganizationId);
        if (organization == null)
            return BadRequest("Invalid OrganizationId");

        if (!await _externalApiKeyService.IsApiKeyValidAsync(Request.Headers["X-Api-Key"].FirstOrDefault(), organization.GetExternalTicketKeyVaultSecretName()))
            return Unauthorized("Invalid API key");

        try
        {
            var office = await _organizationRepository.GetOfficeByIdAsync(dto.OfficeId, dto.OrganizationId);
            if (office == null)
                return BadRequest("Invalid OfficeId for OrganizationId");

            var code = await _organizationManager.GenerateEntityCodeAsync(dto.OrganizationId, EntityType.Ticket);
            var ticket = dto.ToModel(code, SystemUserId);

            await _ticketRepository.CreateTicketAsync(ticket);
            // Return the ticket as the client sent it; never internal ids.
            return Ok(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating external ticket intake request");
            var saveError = ex.InnerException?.Message ?? ex.Message;
            if (string.IsNullOrWhiteSpace(saveError))
                saveError = "An error occurred while creating the ticket";
            await _externalPropertyUploadLogService.LogExternalSaveFailureAsync(
                dto.OrganizationId,
                dto.OfficeId,
                null,
                null,
                PropertyUploadLogEvents.TicketCreate,
                PropertyUploadLogOperations.CreateTicket,
                saveError);
            return ServerError("An error occurred while creating the ticket");
        }
    }
    #endregion
}
