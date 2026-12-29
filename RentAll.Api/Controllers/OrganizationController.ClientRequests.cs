using RentAll.Api.Dtos.Organizations.ClientRequests;

namespace RentAll.Api.Controllers
{
    public partial class OrganizationController
    {
        #region Get

        [HttpGet("client-requests")]
        public async Task<IActionResult> GetClientRequestsAsync()
        {
            if (!IsSuperAdmin())
                return Unauthorized("You do not have access to do this. Please contact your administrator.");

            try
            {
                var clientRequests = await _clientRequestManager.GetClientRequestsAsync();
                return Ok(clientRequests.Select(clientRequest => new ClientRequestResponseDto(clientRequest)));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting client requests");
                return ServerError("The client requests could not be loaded.");
            }
        }

        [HttpGet("client-requests/{clientRequestId:guid}")]
        public async Task<IActionResult> GetClientRequestByIdAsync(Guid clientRequestId)
        {
            if (!IsSuperAdmin())
                return Unauthorized("You do not have access to do this. Please contact your administrator.");

            try
            {
                var clientRequest = await _clientRequestManager.GetClientRequestByIdAsync(clientRequestId);
                if (clientRequest == null)
                    return NotFound("The client request could not be found. Please refresh the page and try again.");

                var response = new ClientRequestResponseDto(clientRequest);
                if (!string.IsNullOrWhiteSpace(clientRequest.LogoPath))
                    response.Logo = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(SystemOrganizationId, null, clientRequest.LogoPath, ImageType.Logos);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting client request {ClientRequestId}", clientRequestId);
                return ServerError("The client request could not be loaded.");
            }
        }

        #endregion

        #region Put

        [HttpPut("client-requests/{clientRequestId:guid}")]
        public async Task<IActionResult> UpdateClientRequestAsync(Guid clientRequestId, [FromBody] ClientRequestUpdateDto dto)
        {
            if (!IsSuperAdmin())
                return Unauthorized("You do not have access to do this. Please contact your administrator.");

            if (dto == null)
                return BadRequest("Client request is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var clientRequest = await _clientRequestManager.UpdateClientRequestAsync(dto.ToModel(clientRequestId), dto.Logo, CurrentUser);
                if (clientRequest == null)
                    return NotFound("The client request could not be found. Please refresh the page and try again.");

                var response = new ClientRequestResponseDto(clientRequest);
                if (!string.IsNullOrWhiteSpace(clientRequest.LogoPath))
                    response.Logo = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(SystemOrganizationId, null, clientRequest.LogoPath, ImageType.Logos);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating client request {ClientRequestId}", clientRequestId);
                return ServerError("The client request could not be saved.");
            }
        }

        [HttpPut("client-requests/{clientRequestId:guid}/status")]
        public async Task<IActionResult> UpdateClientRequestStatusAsync(Guid clientRequestId, [FromBody] ClientRequestStatusUpdateDto dto)
        {
            if (!IsSuperAdmin())
                return Unauthorized("You do not have access to do this. Please contact your administrator.");

            if (dto == null)
                return BadRequest("Status is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var clientRequest = await _clientRequestManager.UpdateClientRequestStatusAsync(clientRequestId, (ClientRequestStatus)dto.ClientRequestStatusId, dto.OrganizationId, CurrentUser);
                if (clientRequest == null)
                    return NotFound("The client request could not be found. Please refresh the page and try again.");

                return Ok(new ClientRequestResponseDto(clientRequest));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating client request {ClientRequestId}", clientRequestId);
                return ServerError("The client request could not be saved.");
            }
        }

        #endregion
    }
}
