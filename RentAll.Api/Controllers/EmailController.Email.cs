namespace RentAll.Api.Controllers
{
    public partial class EmailController
    {
        #region Get

        [HttpPost("search")]
        public async Task<IActionResult> GetEmailsAsync([FromBody] GetEmailsDto dto)
        {
            if (dto == null)
                return BadRequest("Email search criteria is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var criteria = dto.ToCriteria(CurrentOrganizationId);
                var emails = await _emailRepository.GetEmailsAsync(criteria);
                var response = emails.Select(email => new EmailResponseDto(email)).ToList();
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting emails");
                return ServerError("The emails could not be loaded.");
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetEmailsByOfficeIdsAsync()
        {
            try
            {
                var emails = await _emailRepository.GetEmailsByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);
                var response = new List<EmailResponseDto>();
                foreach (var email in emails)
                {
                    var dto = new EmailResponseDto(email);
                    response.Add(dto);
                }
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all emails");
                return ServerError("The emails could not be loaded.");
            }
        }

        [HttpGet("{emailId:guid}")]
        public async Task<IActionResult> GetEmailByIdAsync(Guid emailId)
        {
            if (emailId == Guid.Empty)
                return BadRequest("Email is required.");

            try
            {
                var email = await _emailRepository.GetEmailByIdAsync(emailId, CurrentOrganizationId);
                if (email == null)
                    return NotFound("The email could not be found. Please refresh the page and try again.");

                var response = new EmailResponseDto(email);
                try
                {
                    response.FileDetails = await _fileAttachmentHelper.GetDocumentDetailsForResponseAsync(
                        email.OrganizationId,
                        email.OfficeName,
                        email.AttachmentPath);
                }
                catch (Exception attachmentEx)
                {
                    _logger.LogWarning(
                        attachmentEx,
                        "Unable to load attachment details for email {EmailId}",
                        emailId);
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting email by ID: {EmailId}", emailId);
                return ServerError("The email could not be loaded.");
            }
        }
        #endregion

        #region Post
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateEmailDto dto)
        {
            if (dto == null)
                return BadRequest("Email information is required.");

            var (isValid, errorMessage) = dto.IsValid(CurrentOrganizationId, CurrentOfficeAccess);
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var org = await _organizationRepository.GetOrganizationByIdAsync(dto.OrganizationId);
                var email = dto.ToModel(CurrentUser);
                var result = await _emailManager.SendEmail(org?.GetSendGridKeyVaultSecretName(), email);

                if (result.EmailStatus == EmailStatus.Succeeded)
                    return Ok(new EmailResponseDto(result));

                if (result.EmailStatus == EmailStatus.Failed)
                    return StatusCode(StatusCodes.Status502BadGateway, new EmailResponseDto(result));

                return Accepted(new EmailResponseDto(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating email");
                return ServerError("The email could not be saved.");
            }
        }

        #endregion

        #region Delete
        [HttpDelete("{emailId}")]
        public async Task<IActionResult> DeleteEmailByIdAsync(Guid emailId)
        {
            try
            {
                // Check if user exists then check/delete logo
                var email = await _emailRepository.GetEmailByIdAsync(emailId, CurrentOrganizationId);
                if (email != null && !string.IsNullOrWhiteSpace(email.AttachmentPath))
                    await _fileService.DeleteDocumentAsync(email.OrganizationId, email.OfficeName, email.AttachmentPath);

                await _emailRepository.DeleteEmailByIdAsync(emailId, CurrentOrganizationId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting EmailHtml for organization: {OrganizationId}", CurrentOrganizationId);
                return ServerError("The email templates could not be deleted.");
            }
        }
        #endregion
    }
}
