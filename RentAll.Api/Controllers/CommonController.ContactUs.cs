using RentAll.Api.Services;
using RentAll.Domain.Models.Common;
using System.Net;

namespace RentAll.Api.Controllers
{
    public partial class CommonController
    {
        private const int ContactUsMaxPerWindow = 5;
        private static readonly TimeSpan ContactUsWindow = TimeSpan.FromHours(1);

        /// <summary>Sends the public Contact Us form to and from the RentAll Exchange contact address (SendGridSettings:ContactUsToEmail).</summary>
        [HttpPost("contact-us")]
        public async Task<IActionResult> SendContactUs([FromBody] ContactUsRequestDto dto)
        {
            if (dto == null)
                return BadRequest("Contact details are required.");

            // Bots fill in the hidden field; answer as if sent so they do not retry.
            if (dto.IsBot)
                return Ok();

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid contact details.");
            if (!IsValidEmail(dto.Email.Trim()))
                return BadRequest("Please enter a valid email.");

            if (!RequestRateLimiter.TryRecord("contact-us", GetClientIp(), ContactUsMaxPerWindow, ContactUsWindow))
                return StatusCode(StatusCodes.Status429TooManyRequests, ErrorResponse("Too many messages. Please try again later."));

            try
            {
                var toEmail = _sendGridSettings.ContactUsToEmail?.Trim();
                var sendGridName = await GetContactUsSendGridNameAsync();
                if (string.IsNullOrWhiteSpace(toEmail) || string.IsNullOrWhiteSpace(sendGridName))
                {
                    _logger.LogError("Contact Us cannot send: SendGridSettings:ContactUsToEmail is empty, or the RentAll Exchange (system) organization has no SendGrid key (SuffixKeyName).");
                    return ServerError("Your message could not be sent. Please call or email us instead.");
                }

                await _emailService.SendEmailAsync(sendGridName, BuildContactUsMessage(dto, toEmail));
                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending Contact Us message");
                return ServerError("Your message could not be sent. Please call or email us instead.");
            }
        }

        // The RentAll Exchange (system) organization's SendGrid key, the same key Billing emails are sent with.
        private async Task<string?> GetContactUsSendGridNameAsync()
        {
            var organization = await _organizationRepository.GetOrganizationByIdAsync(SystemOrganizationId);
            return organization?.GetSendGridKeyVaultSecretName();
        }

        private static EmailMessage BuildContactUsMessage(ContactUsRequestDto dto, string toEmail)
        {
            var name = dto.Name.Trim();
            var email = dto.Email.Trim();
            var comments = dto.Comments.Trim();
            var html =
                "<p>A message was sent from the Contact Us form on rentallexchange.com.</p>" +
                $"<p><strong>Name:</strong> {WebUtility.HtmlEncode(name)}<br>" +
                $"<strong>Email:</strong> {WebUtility.HtmlEncode(email)}</p>" +
                $"<p><strong>Comments:</strong><br>{WebUtility.HtmlEncode(comments).Replace("\n", "<br>")}</p>";

            return new EmailMessage
            {
                FromRecipient = new EmailAddress { Email = toEmail, Name = "RentAll Exchange Contact Us" },
                ToRecipients = [new EmailAddress { Email = toEmail }],
                Subject = $"Contact Us: {name}",
                PlainTextContent = $"A message was sent from the Contact Us form on rentallexchange.com.\n\nName: {name}\nEmail: {email}\n\nComments:\n{comments}",
                HtmlContent = html
            };
        }
    }
}
