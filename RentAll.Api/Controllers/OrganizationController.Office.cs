using RentAll.Domain.Models.Common;

namespace RentAll.Api.Controllers
{
    public partial class OrganizationController
    {

        #region Get
        [HttpGet("office/{organizationId:guid}")]
        public async Task<IActionResult> GetAllOffices(Guid organizationId, [FromQuery] bool forOwnAccess = false)
        {
            try
            {
                IEnumerable<Office> offices;
                if (IsSuperAdmin())
                    offices = await _organizationRepository.GetOfficesByOrganizationIdAsync(organizationId);
                else if (IsAdmin() || (forOwnAccess && await CanChangeOwnAccessAsync()))
                    offices = await _organizationRepository.GetOfficesByOrganizationIdAsync(CurrentOrganizationId);
                else
                    offices = await _organizationRepository.GetOfficesByOfficeIdsAsync(CurrentOrganizationId, CurrentOfficeAccess);

                var response = new List<OfficeResponseDto>();
                foreach (var office in offices)
                {
                    var dto = new OfficeResponseDto(office);
                    dto.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(office.OrganizationId, null, office.LogoPath, ImageType.Logos);
                    response.Add(dto);
                }
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all offices");
                return ServerError("The offices could not be loaded.");
            }
        }

        [HttpGet("office/{officeId}")]
        public async Task<IActionResult> GetOfficeById(int officeId)
        {
            if (officeId <= 0)
                return BadRequest("Office is required.");

            if (!CanViewOfficeSettings(officeId))
                return OfficeSettingsDenied();

            try
            {
                var office = await _organizationRepository.GetOfficeByIdAsync(officeId, CurrentOrganizationId);
                if (office == null)
                    return NotFound("The office could not be found. Please refresh the page and try again.");

                var response = new OfficeResponseDto(office);
                response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(office.OrganizationId, null, office.LogoPath, ImageType.Logos);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting office by ID: {OfficeId}", officeId);
                return ServerError("The office could not be loaded.");
            }
        }
        #endregion

        #region Post
        [HttpPost("office")]
        public async Task<IActionResult> CreateOffice([FromBody] OfficeCreateDto dto)
        {
            if (dto == null)
                return BadRequest("Office information is required.");

            if (!IsSuperAdmin() && !IsAdmin() && !HasUserGroup(RoleType.PartnerAdmin))
                return StatusCode(StatusCodes.Status403Forbidden, "Only an administrator can add an office.");

            var organizationId = IsSuperAdmin() ? dto.OrganizationId : CurrentOrganizationId;
            var (isValid, errorMessage) = dto.IsValid(await RequireOfficeManagementContactAsync(organizationId));
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                if (await _organizationRepository.ExistsByOfficeCodeAsync(dto.OfficeCode, organizationId))
                    return Conflict("This office code already exists. Please enter a different one.");

                // Create requested office
                var office = dto.ToModel();
                office.OrganizationId = organizationId;
                office.LogoPath = await _fileAttachmentHelper.SaveImageIfPresentAsync(organizationId, office.Name, dto.FileDetails, ImageType.Logos);
                var createdOffice = await _organizationRepository.CreateAsync(office);

                // Create default cost codes for the office
                await _accountingManager.CreateDefaultCostCodeAsync(createdOffice.OrganizationId, createdOffice.OfficeId);
                await _officeManager.SyncPublicOfficeLogoAsync(createdOffice.OrganizationId, createdOffice.Name, createdOffice.LogoPath, dto.FileDetails);

                var response = new OfficeResponseDto(createdOffice);
                response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(createdOffice.OrganizationId, null, createdOffice.LogoPath, ImageType.Logos);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating office");
                return ServerError("The office could not be saved.");
            }
        }
        #endregion

        #region Put
        [HttpPut("office")]
        public async Task<IActionResult> UpdateOffice([FromBody] OfficeUpdateDto dto)
        {
            if (dto == null)
                return BadRequest("Office information is required.");

            if (!CanEditOfficeSettings(dto.OfficeId))
                return OfficeSettingsDenied();

            var organizationId = IsSuperAdmin() ? dto.OrganizationId : CurrentOrganizationId;
            var (isValid, errorMessage) = dto.IsValid(await RequireOfficeManagementContactAsync(organizationId));
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var existingOffice = await _organizationRepository.GetOfficeByIdAsync(dto.OfficeId, organizationId);
                if (existingOffice == null)
                    return NotFound("The office could not be found. Please refresh the page and try again.");

                if (existingOffice.OfficeCode != dto.OfficeCode)
                {
                    if (await _organizationRepository.ExistsByOfficeCodeAsync(dto.OfficeCode, organizationId))
                        return Conflict("This office code already exists. Please enter a different one.");
                }

                var office = dto.ToModel();
                office.OrganizationId = organizationId;

                office.LogoPath = await _fileAttachmentHelper.ResolveImagePathForUpdateAsync(
                    existingOffice.OrganizationId, existingOffice.Name, dto.FileDetails, ImageType.Logos, existingOffice.LogoPath, dto.LogoPath);

                var updatedOffice = await _organizationRepository.UpdateByIdAsync(office);
                if (!string.Equals(existingOffice.Name?.Trim(), updatedOffice.Name?.Trim(), StringComparison.OrdinalIgnoreCase))
                    await _fileService.DeletePublicOfficeLogoAsync(existingOffice.OrganizationId, existingOffice.Name);
                await _officeManager.SyncPublicOfficeLogoAsync(updatedOffice.OrganizationId, updatedOffice.Name, updatedOffice.LogoPath, dto.FileDetails);
                var response = new OfficeResponseDto(updatedOffice);
                response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(updatedOffice.OrganizationId, null, updatedOffice.LogoPath, ImageType.Logos);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating office: {OfficeId}", dto.OfficeId);
                return ServerError("The office could not be saved.");
            }
        }
        #endregion

        #region Delete
        [HttpDelete("office/{officeId}")]
        public async Task<IActionResult> DeleteOfficeByIdAsync(int officeId)
        {
            if (officeId <= 0)
                return BadRequest("Office is required.");

            if (!IsSuperAdmin() && !IsAdmin())
                return StatusCode(StatusCodes.Status403Forbidden, "Only an administrator can delete an office.");

            try
            {
                // Check if office exists check/delete logo before deleting office
                var existingOffice = await _organizationRepository.GetOfficeByIdAsync(officeId, CurrentOrganizationId);
                if (existingOffice != null && !string.IsNullOrWhiteSpace(existingOffice.LogoPath))
                    await _fileService.DeleteImageAsync(existingOffice.OrganizationId, await GetOfficeNameAsync(officeId), existingOffice.LogoPath, ImageType.Logos);
                if (existingOffice != null)
                    await _fileService.DeletePublicOfficeLogoAsync(existingOffice.OrganizationId, existingOffice.Name);

                await _organizationRepository.DeleteOfficeByIdAsync(officeId);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting office: {OfficeId}", officeId);
                return ServerError("The office could not be deleted.");
            }
        }
        #endregion
    }
}
