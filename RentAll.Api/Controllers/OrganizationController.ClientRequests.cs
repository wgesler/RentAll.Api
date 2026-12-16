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
                return Unauthorized("NoAccess");

            try
            {
                var clientRequests = await _clientRequestManager.GetClientRequestsAsync();
                return Ok(clientRequests.Select(clientRequest => new ClientRequestResponseDto(clientRequest)));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting client requests");
                return ServerError("An error occurred while retrieving client requests");
            }
        }

        [HttpGet("client-requests/{clientRequestId:guid}")]
        public async Task<IActionResult> GetClientRequestByIdAsync(Guid clientRequestId)
        {
            if (!IsSuperAdmin())
                return Unauthorized("NoAccess");

            try
            {
                var clientRequest = await _clientRequestManager.GetClientRequestByIdAsync(clientRequestId);
                if (clientRequest == null)
                    return NotFound("Client request not found");

                var response = new ClientRequestResponseDto(clientRequest);
                if (!string.IsNullOrWhiteSpace(clientRequest.LogoPath))
                    response.Logo = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(SystemOrganizationId, null, clientRequest.LogoPath, ImageType.Logos);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting client request {ClientRequestId}", clientRequestId);
                return ServerError("An error occurred while retrieving the client request");
            }
        }

        #endregion

        #region Put

        [HttpPut("client-requests/{clientRequestId:guid}")]
        public async Task<IActionResult> UpdateClientRequestAsync(Guid clientRequestId, [FromBody] ClientRequestUpdateDto dto)
        {
            if (!IsSuperAdmin())
                return Unauthorized("NoAccess");

            if (dto == null)
                return BadRequest("Client request is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data");

            try
            {
                var clientRequest = await _clientRequestManager.UpdateClientRequestAsync(dto.ToModel(clientRequestId), dto.Logo, CurrentUser);
                if (clientRequest == null)
                    return NotFound("Client request not found");

                var response = new ClientRequestResponseDto(clientRequest);
                if (!string.IsNullOrWhiteSpace(clientRequest.LogoPath))
                    response.Logo = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(SystemOrganizationId, null, clientRequest.LogoPath, ImageType.Logos);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating client request {ClientRequestId}", clientRequestId);
                return ServerError("An error occurred while updating the client request");
            }
        }

        [HttpPut("client-requests/{clientRequestId:guid}/status")]
        public async Task<IActionResult> UpdateClientRequestStatusAsync(Guid clientRequestId, [FromBody] ClientRequestStatusUpdateDto dto)
        {
            if (!IsSuperAdmin())
                return Unauthorized("NoAccess");

            if (dto == null)
                return BadRequest("Status is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data");

            try
            {
                var clientRequest = await _clientRequestManager.UpdateClientRequestStatusAsync(clientRequestId, (ClientRequestStatus)dto.ClientRequestStatusId, dto.OrganizationId, CurrentUser);
                if (clientRequest == null)
                    return NotFound("Client request not found");

                return Ok(new ClientRequestResponseDto(clientRequest));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating client request {ClientRequestId}", clientRequestId);
                return ServerError("An error occurred while updating the client request");
            }
        }

        #endregion
    }
}
