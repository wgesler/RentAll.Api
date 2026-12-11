using System.Collections.Concurrent;
using System.Net;
using RentAll.Domain.Models.Common;

namespace RentAll.Api.Controllers
{
    public partial class CommonController
    {
        private const int ContactUsMaxPerWindow = 5;
        private static readonly TimeSpan ContactUsWindow = TimeSpan.FromHours(1);
        private static readonly ConcurrentDictionary<string, Queue<DateTimeOffset>> ContactUsRequestsByClient = new();

        /// <summary>Sends the public Contact Us form to the RentAll Exchange contact address (SendGridSettings:ContactUsToEmail).</summary>
        [HttpPost("contact-us")]
        public async Task<IActionResult> SendContactUs([FromBody] ContactUsRequestDto dto)
        {
            if (dto == null)
                return BadRequest("Contact details are required");

            // Bots fill in the hidden field; answer as if sent so they do not retry.
            if (dto.IsBot)
                return Ok();

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid contact details");
            if (!IsValidEmail(dto.Email.Trim()))
                return BadRequest("Enter a valid email");

            if (!TryRecordContactUsRequest(GetClientKey()))
                return StatusCode(StatusCodes.Status429TooManyRequests, ErrorResponse("Too many messages. Please try again later."));

            var toEmail = _sendGridSettings.ContactUsToEmail?.Trim();
            var sendGridName = _sendGridSettings.ContactUsSendGridName?.Trim();
            if (string.IsNullOrWhiteSpace(toEmail) || string.IsNullOrWhiteSpace(sendGridName))
            {
                _logger.LogError("Contact Us is not configured. Set SendGridSettings:ContactUsToEmail and SendGridSettings:ContactUsSendGridName.");
                return ServerError("Your message could not be sent. Please call or email us instead.");
            }

            try
            {
                await _emailService.SendEmailAsync(sendGridName, BuildContactUsMessage(dto, toEmail));
                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending Contact Us message");
                return ServerError("Your message could not be sent. Please call or email us instead.");
            }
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
                ToRecipients = [new EmailAddress { Email = toEmail }],
                Subject = $"Contact Us: {name}",
                PlainTextContent = $"A message was sent from the Contact Us form on rentallexchange.com.\n\nName: {name}\nEmail: {email}\n\nComments:\n{comments}",
                HtmlContent = html
            };
        }

        private string GetClientKey()
        {
            var forwardedFor = Request.Headers["X-Forwarded-For"].ToString();
            var client = string.IsNullOrWhiteSpace(forwardedFor) ? HttpContext.Connection.RemoteIpAddress?.ToString() : forwardedFor.Split(',')[0].Trim();
            return string.IsNullOrWhiteSpace(client) ? "unknown" : client;
        }

        private static bool TryRecordContactUsRequest(string clientKey)
        {
            var now = DateTimeOffset.UtcNow;
            var requests = ContactUsRequestsByClient.GetOrAdd(clientKey, _ => new Queue<DateTimeOffset>());
            lock (requests)
            {
                while (requests.Count > 0 && now - requests.Peek() > ContactUsWindow)
                    requests.Dequeue();
                if (requests.Count >= ContactUsMaxPerWindow)
                    return false;
                requests.Enqueue(now);
                return true;
            }
        }
    }
}
