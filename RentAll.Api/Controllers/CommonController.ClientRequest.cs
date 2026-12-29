using RentAll.Api.Dtos.Organizations.ClientRequests;
using RentAll.Api.Services;

namespace RentAll.Api.Controllers
{
    public partial class CommonController
    {
        private const int ClientRequestMaxPerWindow = 5;
        private static readonly TimeSpan ClientRequestWindow = TimeSpan.FromHours(1);

        /// <summary>Saves the public Get Started form for Super Admin review and emails the RentAll Exchange contact address (SendGridSettings:ContactUsToEmail).</summary>
        [HttpPost("client-request")]
        public async Task<IActionResult> SubmitClientRequest([FromBody] ClientRequestCreateDto dto)
        {
            if (dto == null)
                return BadRequest("Client details are required.");

            // Bots fill in the hidden field; answer as if saved so they do not retry.
            if (dto.IsBot)
                return Ok();

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid client details.");
            if (!IsValidEmail(dto.ContactEmail.Trim()))
                return BadRequest("Please enter a valid contact email.");

            if (!RequestRateLimiter.TryRecord("client-request", GetClientIp(), ClientRequestMaxPerWindow, ClientRequestWindow))
                return StatusCode(StatusCodes.Status429TooManyRequests, ErrorResponse("Too many requests. Please try again later."));

            try
            {
                var (clientRequest, notificationSent) = await _clientRequestManager.SubmitClientRequestAsync(dto.ToModel(), dto.Logo, _sendGridSettings.ContactUsToEmail);
                if (!notificationSent)
                    _logger.LogError("ApplicationError:SubmitClientRequest Client request {ClientRequestId} was saved but the notification email was not sent (check SendGridSettings:ContactUsToEmail and the system organization's SendGrid key).", clientRequest.ClientRequestId);

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ApplicationError:SubmitClientRequest");
                return ServerError("Your form could not be sent. Please call or email us instead.");
            }
        }
    }
}
