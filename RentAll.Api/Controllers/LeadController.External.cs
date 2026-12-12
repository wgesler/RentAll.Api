using Microsoft.AspNetCore.Authorization;
using RentAll.Api.Dtos.Leads.General;
using RentAll.Api.Dtos.Leads.Partners;
using RentAll.Api.Dtos.Leads.Rentals;
using System.Text.Json;

namespace RentAll.Api.Controllers;

public partial class LeadController
{
    #region General

    [AllowAnonymous]
    [HttpPost("external/general")]
    public async Task<IActionResult> CreateExternalGeneralLeadAsync([FromBody] JsonElement body)
    {
        var (parsed, dto, parseError) = CreateExternalLeadGeneralDto.TryParseFromBody(body);
        if (!parsed || dto == null)
            return BadRequest(parseError ?? "Invalid request data");

        var status = await _leadManager.CreateExternalGeneralLeadAsync(dto.ToModel(dto.OrganizationId), Request.Headers["X-Api-Key"].FirstOrDefault());
        // Return the lead as the client sent it; never internal ids.
        return ToExternalLeadResult(status, dto, "An error occurred while creating the general lead");
    }

    #endregion

    #region Rentals

    [AllowAnonymous]
    [HttpPost("external/rentals")]
    public async Task<IActionResult> CreateExternalRentalLeadAsync([FromBody] JsonElement body)
    {
        var (parsed, dto, parseError) = CreateExternalLeadRentalDto.TryParseFromBody(body);
        if (!parsed || dto == null)
            return BadRequest(parseError ?? "Invalid request data");

        var status = await _leadManager.CreateExternalRentalLeadAsync(dto.ToModel(dto.OrganizationId), Request.Headers["X-Api-Key"].FirstOrDefault());
        return ToExternalLeadResult(status, dto, "An error occurred while creating the rental lead");
    }

    #endregion

    #region Partners

    [AllowAnonymous]
    [HttpPost("external/partners")]
    public async Task<IActionResult> CreateExternalPartnerLeadAsync([FromBody] JsonElement body)
    {
        var (parsed, dto, parseError) = CreateExternalLeadPartnerDto.TryParseFromBody(body);
        if (!parsed || dto == null)
            return BadRequest(parseError ?? "Invalid request data");

        var status = await _leadManager.CreateExternalPartnerLeadAsync(dto.ToModel(dto.OrganizationId), Request.Headers["X-Api-Key"].FirstOrDefault());
        return ToExternalLeadResult(status, dto, "An error occurred while creating the partner lead");
    }

    #endregion

    #region Owners

    [AllowAnonymous]
    [HttpPost("external/owners")]
    public async Task<IActionResult> CreateExternalOwnerLeadAsync([FromBody] JsonElement body)
    {
        var (parsed, dto, parseError) = CreateExternalLeadOwnerDto.TryParseFromBody(body);
        if (!parsed || dto == null)
            return BadRequest(parseError ?? "Invalid request data");

        var status = await _leadManager.CreateExternalOwnerLeadAsync(dto.ToModel(dto.OrganizationId), Request.Headers["X-Api-Key"].FirstOrDefault());
        return ToExternalLeadResult(status, dto, "An error occurred while creating the owner lead");
    }
    #endregion

    #region Private Support Methods
    private IActionResult ToExternalLeadResult(ExternalIntakeStatus status, object dto, string saveFailedMessage)
    {
        return status switch
        {
            ExternalIntakeStatus.InvalidOrganization => BadRequest("Invalid OrganizationId"),
            ExternalIntakeStatus.InvalidApiKey => Unauthorized("Invalid API key"),
            ExternalIntakeStatus.InvalidOffice => BadRequest("Invalid OfficeId for OrganizationId."),
            ExternalIntakeStatus.SaveFailed => ServerError(saveFailedMessage),
            _ => Ok(dto)
        };
    }

    #endregion
}
