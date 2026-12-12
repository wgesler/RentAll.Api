using Microsoft.AspNetCore.Authorization;
using RentAll.Api.Dtos.Tickets.Tickets;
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

        // The manager sets the ticket code once the office is confirmed.
        var status = await _ticketManager.CreateExternalTicketAsync(dto.ToModel(string.Empty, SystemUserId), Request.Headers["X-Api-Key"].FirstOrDefault());
        return status switch
        {
            ExternalIntakeStatus.InvalidOrganization => BadRequest("Invalid OrganizationId"),
            ExternalIntakeStatus.InvalidApiKey => Unauthorized("Invalid API key"),
            ExternalIntakeStatus.InvalidOffice => BadRequest("Invalid OfficeId for OrganizationId"),
            ExternalIntakeStatus.SaveFailed => ServerError("An error occurred while creating the ticket"),
            // Return the ticket as the client sent it; never internal ids.
            _ => Ok(dto)
        };
    }
    #endregion
}
