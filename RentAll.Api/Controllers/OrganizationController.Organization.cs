using RentAll.Domain.Models.Common;

namespace RentAll.Api.Controllers
{
    public partial class OrganizationController
    {

        #region Get
        [HttpGet]
        public async Task<IActionResult> GetOrganizationsAsync()
        {
            try
            {
                var orgs = await _organizationRepository.GetOrganizationsAsync();
                var response = new List<OrganizationResponseDto>();
                foreach (var org in orgs)
                {
                    var dto = new OrganizationResponseDto(org);
                    dto.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(org.OrganizationId, null, org.LogoPath, ImageType.Logos);
                    response.Add(dto);
                }
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all organizations");
                return ServerError("The organizations could not be loaded.");
            }
        }

        [HttpGet("{organizationId}")]
        public async Task<IActionResult> GetOrganizationByIdAsync(Guid organizationId)
        {
            try
            {
                var org = await _organizationRepository.GetOrganizationByIdAsync(organizationId);
                if (org == null)
                    return NotFound("The organization could not be found. Please refresh the page and try again.");

                var response = new OrganizationResponseDto(org);
                response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(org.OrganizationId, null, org.LogoPath, ImageType.Logos);
                await AttachCodeSequencesAsync(response);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting organization by ID: {OrganizationId}", organizationId);
                return ServerError("The organization could not be loaded.");
            }
        }

        #endregion

        #region Post

        [HttpPost]
        public async Task<IActionResult> CreateOrganization([FromBody] CreateOrganizationDto dto)
        {
            if (!IsSuperAdmin())
                return Unauthorized("You do not have access to do this. Please contact your administrator.");

            if (dto == null)
                return BadRequest("Organization information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            var organizationId = Guid.NewGuid();
            string? savedLogoPath = null;
            var needsCleanup = false;

            try
            {
                var adminEmail = $"admin@{dto.Domain.Trim()}";
                if (await _userRepository.ExistsByEmailAsync(adminEmail))
                    return Conflict($"The login {adminEmail} already exists. Please use a different domain.");

                var code = await _organizationManager.GenerateEntityCodeAsync();
                var model = dto.ToModel(code, CurrentUser);
                model.OrganizationId = organizationId;

                if (dto.FileDetails != null && !string.IsNullOrWhiteSpace(dto.FileDetails.File))
                {
                    try
                    {
                        savedLogoPath = await _fileAttachmentHelper.SaveImageIfPresentAsync(
                            organizationId, null, dto.FileDetails, ImageType.Logos);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error saving organization logo during create for organization {OrganizationId}", organizationId);
                        return ServerError("The organization logo could not be saved. Please try again without a logo.");
                    }
                }

                model.LogoPath = savedLogoPath;

                needsCleanup = true;
                var created = await _organizationRepository.CreateAsync(model);
                await _organizationRepository.CreateFeatureAsync(new Feature { OrganizationId = created.OrganizationId, FeatureTypeId = FeatureType.MainProgram, HasAccess = true });
                await _officeManager.CreateMainOfficeForNewOrganizationAsync(created, dto.FileDetails, dto.AdminPassword, CurrentUser);
                needsCleanup = false;
                var response = new OrganizationResponseDto(created);
                response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(
                    created.OrganizationId, null, created.LogoPath, ImageType.Logos);

                return Ok(response);
            }
            catch (Exception ex)
            {
                if (needsCleanup)
                {
                    try
                    {
                        await _organizationRepository.DeleteOrganizationByIdAsync(organizationId);
                    }
                    catch (Exception cleanupEx)
                    {
                        _logger.LogWarning(cleanupEx, "Failed to clean up organization after create failure: {OrganizationId}", organizationId);
                    }
                }

                if (!string.IsNullOrWhiteSpace(savedLogoPath))
                {
                    try
                    {
                        await _fileService.DeleteImageAsync(organizationId, null, savedLogoPath, ImageType.Logos);
                    }
                    catch (Exception cleanupEx)
                    {
                        _logger.LogWarning(cleanupEx, "Failed to clean up logo after organization create failure: {LogoPath}", savedLogoPath);
                    }
                }

                _logger.LogError(ex, "Error creating organization");
                return ServerError("The organization could not be saved.");
            }
        }

        #endregion

        #region Put

        [HttpPut]
        public async Task<IActionResult> UpdateOrganization([FromBody] UpdateOrganizationDto dto)
        {
            if (!IsSuperAdmin())
                return Unauthorized("You do not have access to do this. Please contact your administrator.");

            if (dto == null)
                return BadRequest("Organization information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var existing = await _organizationRepository.GetOrganizationByIdAsync(dto.OrganizationId);
                if (existing == null)
                    return NotFound("The organization could not be found. Please refresh the page and try again.");

                // If OrganizationCode changed, ensure new one is unique
                if (!string.Equals(existing.OrganizationCode, dto.OrganizationCode, StringComparison.OrdinalIgnoreCase))
                    return Conflict("The organization code cannot be changed.");

                var model = dto.ToModel(CurrentUser);
                model.CurrentInvoiceNo = existing.CurrentInvoiceNo;

                model.LogoPath = await _fileAttachmentHelper.ResolveImagePathForUpdateAsync(
                    existing.OrganizationId, null, dto.FileDetails, ImageType.Logos, existing.LogoPath, dto.LogoPath);

                var updated = await _organizationRepository.UpdateByIdAsync(model);
                var response = new OrganizationResponseDto(updated);
                response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(updated.OrganizationId, null, updated.LogoPath, ImageType.Logos);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating organization: {OrganizationId}", dto.OrganizationId);
                return ServerError("The organization could not be saved.");
            }
        }

        #endregion

        #region Delete

        [HttpDelete("{organizationId}")]
        public async Task<IActionResult> DeleteOrganizationByIdAsync(Guid organizationId)
        {
            if (!IsSuperAdmin())
                return Unauthorized("You do not have access to do this. Please contact your administrator.");

            if (organizationId == Guid.Empty)
                return BadRequest("Organization is required.");

            try
            {
                var users = await _userRepository.GetUsersByOrganizationIdAsync(organizationId);
                if (users != null)
                    return BadRequest("This organization still has users and cannot be deleted. Please remove its users first.");

                // Check if organization exists then check/delete logo
                var existing = await _organizationRepository.GetOrganizationByIdAsync(organizationId);
                if (existing != null && !string.IsNullOrWhiteSpace(existing.LogoPath))
                    await _fileService.DeleteImageAsync(existing.OrganizationId, null, existing.LogoPath, ImageType.Logos);

                // Delete all documents/receipts as well (TBD)

                await _organizationRepository.DeletePartnerSharesByOrganizationIdAsync(organizationId);
                await _organizationRepository.DeleteOrganizationByIdAsync(organizationId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting organization: {OrganizationId}", organizationId);
                return ServerError("The organization could not be deleted.");
            }
        }

        #endregion

        #region Private Methods
        private async Task AttachCodeSequencesAsync(OrganizationResponseDto response)
        {
            var sequences = await _organizationManager.GetCodeSequencesAsync(response.OrganizationId);
            response.CodeSequences = (sequences ?? [])
                .Select(sequence => new CodeSequenceResponseDto(sequence))
                .ToList();
        }
        #endregion
    }
}
