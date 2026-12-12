using RentAll.Api.Dtos.Contacts;
using RentAll.Api.Dtos.Organizations.StateForms;
using RentAll.Api.Dtos.Properties.PropertyAgreements;
using RentAll.Domain.Helpers;
using RentAll.Domain.Models.Leads;

namespace RentAll.Api.Controllers
{
    public partial class CommonController
    {
        #region Get
        [HttpGet("owner-form/{token}")]
        public async Task<IActionResult> GetPublicOwnerFormByTokenAsync(string token)
        {
            try
            {
                var (share, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var ownerInventoryInformation = await _leadRepository.GetOwnerInventoryInformationByOwnerIdAsync(owner.OwnerId, owner.OrganizationId);
                return Ok(new PublicOwnerFormResponseDto(owner, ownerInventoryInformation, share.ExpiresOn));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner form by token");
                return ServerError("An error occurred while retrieving owner form");
            }
        }

        [HttpGet("owner-form/{token}/stateforms")]
        public async Task<IActionResult> GetPublicOwnerFormStateFormsByTokenAsync(string token, [FromQuery] string? stateCode = null, [FromQuery] Guid? organizationId = null)
        {
            try
            {
                var (share, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var resolvedOrganizationId = organizationId ?? owner.OrganizationId;
                if (organizationId.HasValue && organizationId.Value != owner.OrganizationId)
                    return BadRequest("OrganizationId does not match owner form token");

                var ownerStateCode = (owner.State ?? string.Empty).Trim().ToUpperInvariant();
                if (ownerStateCode.Length != 2)
                {
                    var ownerContact = await GetOwnerContactAsync(owner);
                    ownerStateCode = (ownerContact?.State ?? string.Empty).Trim().ToUpperInvariant();
                }
                var allForms = await _organizationManager.GetOwnerFormStateFormsAsync(resolvedOrganizationId, ownerStateCode, stateCode);
                if (allForms.Count == 0)
                    return Ok(Array.Empty<StateFormResponseDto>());

                var organizationGuid = resolvedOrganizationId;
                var response = new List<StateFormResponseDto>();
                foreach (var stateForm in allForms)
                {
                    var dto = new StateFormResponseDto(stateForm);
                    if (organizationGuid != Guid.Empty)
                    {
                        dto.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(
                            organizationGuid,
                            null,
                            stateForm.Path,
                            ImageType.StateForm);
                    }
                    response.Add(dto);
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner state forms by token");
                return ServerError("An error occurred while retrieving owner state forms");
            }
        }

        [HttpGet("owner-form/{token}/stateforms/{stateCode}")]
        public Task<IActionResult> GetPublicOwnerFormStateFormsByTokenAndStateAsync(string token, string stateCode, [FromQuery] Guid? organizationId = null)
        {
            return GetPublicOwnerFormStateFormsByTokenAsync(token, stateCode, organizationId);
        }

        [HttpGet("owner-form/{token}/lead-owner")]
        public async Task<IActionResult> GetPublicOwnerLeadByTokenAsync(string token)
        {
            try
            {
                var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                return Ok(new LeadOwnerResponseDto(owner));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner lead by token");
                return ServerError("An error occurred while retrieving owner lead");
            }
        }

        [HttpGet("owner-form/{token}/organization")]
        public async Task<IActionResult> GetPublicOwnerOrganizationByTokenAsync(string token)
        {
            try
            {
                var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var organization = await _organizationRepository.GetOrganizationByIdAsync(owner.OrganizationId);
                if (organization == null)
                    return NotFound("Organization not found");

                return Ok(new OrganizationResponseDto(organization));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner organization by token");
                return ServerError("An error occurred while retrieving owner organization");
            }
        }

        [HttpGet("owner-form/{token}/office")]
        public async Task<IActionResult> GetPublicOwnerOfficeByTokenAsync(string token)
        {
            try
            {
                var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var office = await _organizationRepository.GetOfficeByIdAsync(owner.OfficeId, owner.OrganizationId);
                if (office == null)
                    return NotFound("Office not found");

                return Ok(new OfficeResponseDto(office));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner office by token");
                return ServerError("An error occurred while retrieving owner office");
            }
        }

        [HttpGet("owner-form/{token}/offices")]
        public async Task<IActionResult> GetPublicOwnerOfficesByTokenAsync(string token)
        {
            try
            {
                var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var offices = await _organizationRepository.GetOfficesByOrganizationIdAsync(owner.OrganizationId);
                var response = (offices ?? Enumerable.Empty<Office>())
                    .Where(office => office.IsActive)
                    .Select(office => new OfficeResponseDto(office));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner offices by token");
                return ServerError("An error occurred while retrieving owner offices");
            }
        }

        [HttpGet("owner-form/{token}/accounting-office")]
        public async Task<IActionResult> GetPublicOwnerAccountingOfficeByTokenAsync(string token)
        {
            try
            {
                var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(owner.OrganizationId, owner.OfficeId);
                if (accountingOffice == null)
                    return Ok();

                var response = new AccountingOfficeResponseDto(accountingOffice);
                if (!string.IsNullOrWhiteSpace(accountingOffice.LogoPath))
                {
                    var office = await _organizationRepository.GetOfficeByIdAsync(owner.OfficeId, owner.OrganizationId);
                    var officeName = office?.Name;
                    response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(
                        accountingOffice.OrganizationId,
                        officeName,
                        accountingOffice.LogoPath,
                        ImageType.Logos);

                    // Fallback when logos may not resolve by office name.
                    if (response.FileDetails == null)
                    {
                        response.FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(
                            accountingOffice.OrganizationId,
                            null,
                            accountingOffice.LogoPath,
                            ImageType.Logos);
                    }
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner accounting office by token");
                return ServerError("An error occurred while retrieving owner accounting office");
            }
        }

        [HttpGet("owner-form/{token}/property")]
        public async Task<IActionResult> GetPublicOwnerPropertyByTokenAsync(string token, [FromQuery] string? propertyCode = null)
        {
            try
            {
                var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var resolvedPropertyCode = (propertyCode ?? owner.PropertyCode ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(resolvedPropertyCode))
                    return Ok();

                var property = await _propertyRepository.GetPropertyByCodeAsync(resolvedPropertyCode, owner.OrganizationId);
                if (property == null)
                    return Ok();

                return Ok(new PropertyResponseDto(property));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner property by token");
                return ServerError("An error occurred while retrieving owner property");
            }
        }

        [HttpGet("owner-form/{token}/property/{propertyId}")]
        public async Task<IActionResult> GetPublicOwnerPropertyByTokenAndPropertyIdAsync(string token, Guid propertyId)
        {
            if (propertyId == Guid.Empty)
                return BadRequest("Property ID is required");

            try
            {
                var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var property = await GetOwnerScopedPropertyByIdAsync(owner, propertyId);
                if (property == null)
                    return Ok();

                return Ok(new PropertyResponseDto(property));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner property by token and property id");
                return ServerError("An error occurred while retrieving owner property");
            }
        }

        [HttpGet("owner-form/{token}/property-agreement")]
        public async Task<IActionResult> GetPublicOwnerPropertyAgreementByTokenAsync(string token)
        {
            try
            {
                var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var propertyCode = (owner.PropertyCode ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(propertyCode))
                    return Ok();

                var property = await _propertyRepository.GetPropertyByCodeAsync(propertyCode, owner.OrganizationId);
                if (property == null)
                    return Ok();

                var propertyAgreement = await _propertyRepository.GetPropertyAgreementByPropertyIdAsync(property.PropertyId);
                if (propertyAgreement == null)
                    return Ok();

                return Ok(new PropertyAgreementResponseDto(propertyAgreement));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner property agreement by token");
                return ServerError("An error occurred while retrieving owner property agreement");
            }
        }

        [HttpGet("owner-form/{token}/property-information")]
        public async Task<IActionResult> GetPublicOwnerPropertyInformationByTokenAsync(string token)
        {
            try
            {
                var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var propertyCode = (owner.PropertyCode ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(propertyCode))
                    return Ok();

                var property = await _propertyRepository.GetPropertyByCodeAsync(propertyCode, owner.OrganizationId);
                if (property == null)
                    return Ok();

                var propertyInformation = await _propertyRepository.GetPropertyInformationByPropertyIdAsync(property.PropertyId, owner.OrganizationId);
                if (propertyInformation == null)
                    return Ok();

                return Ok(new PropertyInformationResponseDto(propertyInformation));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner property information by token");
                return ServerError("An error occurred while retrieving owner property information");
            }
        }

        [HttpGet("owner-form/{token}/property-information/{propertyId}")]
        public async Task<IActionResult> GetPublicOwnerPropertyInformationByTokenAndPropertyIdAsync(string token, Guid propertyId)
        {
            if (propertyId == Guid.Empty)
                return BadRequest("Property ID is required");

            try
            {
                var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var property = await GetOwnerScopedPropertyByIdAsync(owner, propertyId);
                if (property == null)
                    return Ok();

                var propertyInformation = await _propertyRepository.GetPropertyInformationByPropertyIdAsync(property.PropertyId, owner.OrganizationId);
                if (propertyInformation == null)
                    return Ok();

                return Ok(new PropertyInformationResponseDto(propertyInformation));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner property information by token and property id");
                return ServerError("An error occurred while retrieving owner property information");
            }
        }

        [HttpGet("owner-form/{token}/agreement-information")]
        public async Task<IActionResult> GetPublicOwnerAgreementInformationByTokenAsync(string token)
        {
            try
            {
                var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var property = await _propertyRepository.GetPropertyByCodeAsync(owner.PropertyCode!, owner.OrganizationId);
                var agreementInformation = await _leadRepository.GetOwnerAgreementInformationByScopeAsync(
                    owner.OrganizationId,
                    owner.OfficeId,
                    property != null ? property.PropertyId : null
                );

                if (agreementInformation == null)
                    return Ok();

                return Ok(new OwnerAgreementInformationResponseDto(agreementInformation));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner agreement information by token");
                return ServerError("An error occurred while retrieving owner agreement information");
            }
        }

        [HttpGet("owner-form/{token}/templates")]
        public async Task<IActionResult> GetPublicOwnerTemplateHtmlByTokenAsync(string token, [FromQuery] string? propertyCode = null)
        {
            try
            {
                var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var propertyId = await ResolvePublicOwnerHtmlPropertyIdAsync(owner, propertyCode);
                var ownerHtml = await _leadRepository.GetOwnerHtmlByPropertyIdAsync(propertyId, owner.OrganizationId);
                if (ownerHtml == null)
                    return Ok();

                return Ok(new OwnerHtmlResponseDto(ownerHtml));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner template html by token");
                return ServerError("An error occurred while retrieving owner template");
            }
        }

        [HttpGet("owner-form/{token}/property/{propertyId}/templates")]
        public async Task<IActionResult> GetPublicOwnerTemplateHtmlByTokenAndPropertyIdAsync(string token, Guid propertyId)
        {
            if (propertyId == Guid.Empty)
                return BadRequest("Property ID is required");

            try
            {
                var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var property = await GetOwnerScopedPropertyByIdAsync(owner, propertyId);
                var resolvedPropertyId = property?.PropertyId ?? Guid.Empty;
                var ownerHtml = await _leadRepository.GetOwnerHtmlByPropertyIdAsync(resolvedPropertyId, owner.OrganizationId);
                if (ownerHtml == null)
                    return Ok();

                return Ok(new OwnerHtmlResponseDto(ownerHtml));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner template html by token and property id");
                return ServerError("An error occurred while retrieving owner template");
            }
        }

        [HttpGet("owner-form/{token}/owner-html")]
        public async Task<IActionResult> GetPublicOwnerHtmlByTokenAsync(string token)
        {
            try
            {
                var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var property = await _propertyRepository.GetPropertyByCodeAsync(owner.PropertyCode!, owner.OrganizationId);
                var propertyId = property?.PropertyId ?? Guid.Empty;
                var ownerHtml = await _leadRepository.GetOwnerHtmlByPropertyIdAsync(propertyId, owner.OrganizationId);
                if (ownerHtml == null)
                    return Ok();

                return Ok(new OwnerHtmlResponseDto(ownerHtml));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner HTML by token");
                return ServerError("An error occurred while retrieving owner HTML");
            }
        }

        [HttpGet("owner-form/{token}/contact")]
        public async Task<IActionResult> GetPublicOwnerContactByTokenAsync(string token)
        {
            try
            {
                var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var contact = await GetOwnerContactAsync(owner);
                if (contact == null)
                    return Ok();

                return Ok(new ContactResponseDto(contact));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner contact by token");
                return ServerError("An error occurred while retrieving owner contact");
            }
        }

        [HttpGet("owner-form/{token}/properties")]
        public async Task<IActionResult> GetPublicOwnerPropertiesByTokenAsync(string token)
        {
            try
            {
                var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var contact = await GetOwnerContactAsync(owner);
                if (contact == null)
                    return Ok(Array.Empty<PropertyListResponseDto>());

                var ownerOfficeAccess = owner.OfficeId > 0 ? owner.OfficeId.ToString() : string.Empty;
                var properties = await _propertyRepository.GetPropertyListByOwnerIdAsync(contact.ContactId, owner.OrganizationId, ownerOfficeAccess);
                var response = properties.Select(p => new PropertyListResponseDto(p));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner properties by token");
                return ServerError("An error occurred while retrieving owner properties");
            }
        }

        [HttpGet("owner-form/{token}/contacts")]
        public async Task<IActionResult> GetPublicOwnerContactsByTokenAsync(string token)
        {
            try
            {
                var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var contact = await GetOwnerContactAsync(owner);
                if (contact == null)
                    return Ok(Array.Empty<ContactResponseDto>());

                return Ok(new[] { new ContactResponseDto(contact) });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting public owner contacts by token");
                return ServerError("An error occurred while retrieving owner contacts");
            }
        }
        #endregion

        #region Put
        [HttpPut("owner-form/{token}")]
        public async Task<IActionResult> SubmitPublicOwnerFormByTokenAsync(string token, [FromBody] SubmitPublicOwnerFormDto dto)
        {
            if (dto == null)
                return BadRequest("Owner form data is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data");

            try
            {
                var (share, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                dto.ApplyTo(owner);
                var (updated, existingInventory) = await _leadManager.SaveOwnerFormAsync(owner, inventory => dto.ApplyTo(inventory), CurrentUser);

                return Ok(new PublicOwnerFormResponseDto(updated, existingInventory, share.ExpiresOn));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting public owner form by token");
                return ServerError("An error occurred while submitting owner form");
            }
        }

        [HttpPut("owner-form/{token}/contact")]
        public async Task<IActionResult> UpsertPublicOwnerContactByTokenAsync(string token, [FromBody] UpsertPublicOwnerContactDto? dto)
        {
            var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
            if (tokenErrorResult != null)
                return tokenErrorResult;

            try
            {
                var request = dto ?? new UpsertPublicOwnerContactDto();
                var (isValid, errorMessage) = request.IsValid();
                if (!isValid)
                    return BadRequest(errorMessage ?? "Invalid owner contact data");
                var contact = await GetOwnerContactAsync(owner);
                var resolvedOfficeId = request.OfficeId.HasValue && request.OfficeId.Value > 0
                    ? request.OfficeId.Value
                    : owner.OfficeId;

                if (contact == null)
                {
                    var code = await _contactManager.GenerateContactCodeAsync(owner.OrganizationId, (int)EntityType.Owner);
                    var createdBy = Guid.Empty;
                    contact = await _contactRepository.CreateAsync(
                        request.ToNewOwnerContactModel(owner, code, resolvedOfficeId, createdBy)
                    );
                }
                else
                {
                    request.ApplyToExistingOwnerContact(contact, owner, resolvedOfficeId, Guid.Empty);
                    contact = await _contactRepository.UpdateByIdAsync(contact);
                }

                return Ok(new ContactResponseDto(contact));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error upserting public owner contact by token");
                return ServerError("An error occurred while saving owner contact");
            }
        }

        [HttpPut("owner-form/{token}/property")]
        public async Task<IActionResult> UpsertPublicOwnerPropertyByTokenAsync(string token, [FromBody] UpsertPublicOwnerPropertyDto? dto)
        {
            var (_, owner, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
            if (tokenErrorResult != null)
                return tokenErrorResult;

            try
            {
                var request = dto ?? new UpsertPublicOwnerPropertyDto();
                var (isRequestValid, requestError) = request.IsValid();
                if (!isRequestValid)
                    return BadRequest(requestError ?? "Invalid owner property data");
                var requestOrganizationId = Guid.TryParse((request.OrganizationId ?? string.Empty).Trim(), out var parsedOrganizationId)
                    ? parsedOrganizationId
                    : (Guid?)null;
                if (requestOrganizationId.HasValue && requestOrganizationId.Value != owner.OrganizationId)
                    return BadRequest("OrganizationId does not match owner form token");

                var ownerContact = await GetOwnerContactAsync(owner);

                var createDto = request.ToCreatePropertyDto(owner, ownerContact?.ContactId);
                createDto.Owner2Id = null;
                createDto.Owner3Id = null;

                var (isValid, errorMessage) = createDto.IsValid();
                if (!isValid)
                    return BadRequest(errorMessage ?? "Invalid request data");

                var existingProperty = await _propertyManager.FindOwnerFormPropertyAsync(createDto.PropertyCode, owner.OrganizationId, createDto.OfficeId);
                if (existingProperty == null)
                {
                    var created = await _propertyManager.CreateOwnerFormPropertyAsync(owner, createDto.ToModel(Guid.Empty));
                    return Ok(new PropertyResponseDto(created));
                }

                var updated = await _propertyManager.UpdateOwnerFormPropertyAsync(owner, createDto.ToUpdateDto(existingProperty.PropertyId).ToModel(Guid.Empty), existingProperty);
                return Ok(new PropertyResponseDto(updated));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error upserting public owner property by token");
                return ServerError("An error occurred while saving owner property");
            }
        }
        #endregion

        #region Post
        [HttpPost("owner-form/{token}/generate-download")]
        public async Task<IActionResult> GeneratePublicOwnerDocumentDownloadByTokenAsync(string token, [FromBody] PublicOwnerDocumentDownloadDto dto)
        {
            if (dto == null)
                return BadRequest("Document data is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data");

            try
            {
                var (_, _, tokenErrorResult) = await GetOwnerFromTokenAsync(token);
                if (tokenErrorResult != null)
                    return tokenErrorResult;

                var pdfBytes = await _pdfGenerationService.ConvertHtmlToPdfAsync(dto.HtmlContent);
                var fileName = string.IsNullOrWhiteSpace(dto.FileName) ? $"document-{Guid.NewGuid()}.pdf" : dto.FileName;
                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating public owner document for download");
                return ServerError("An error occurred while generating the document");
            }
        }
        #endregion

        #region Delete
        // No DELETE owner-form endpoints at this time.
        #endregion

        #region Owner Form Helpers
        // Every owner form endpoint starts here: the link's token must find an owner (expired links are not found).
        private async Task<(LeadOwnerFormShare Share, LeadOwner Owner, IActionResult? ErrorResult)> GetOwnerFromTokenAsync(string token)
        {
            var (share, owner, tokenMissing) = await _leadManager.GetOwnerFromFormTokenAsync(token);
            if (tokenMissing)
                return (null!, null!, BadRequest("Token is required"));
            if (share == null || owner == null)
                return (null!, null!, NotFound("Owner form not found"));

            return (share, owner, null);
        }

        private async Task<Guid> ResolvePublicOwnerHtmlPropertyIdAsync(LeadOwner owner, string? propertyCodeOverride = null)
        {
            var propertyCode = (propertyCodeOverride ?? owner.PropertyCode ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(propertyCode))
                return Guid.Empty;

            var property = await _propertyRepository.GetPropertyByCodeAsync(propertyCode, owner.OrganizationId);
            return property?.PropertyId ?? Guid.Empty;
        }

        private Task<Contact?> GetOwnerContactAsync(LeadOwner owner)
            => _contactManager.GetOwnerLeadContactAsync(owner);

        private async Task<Property?> GetOwnerScopedPropertyByIdAsync(LeadOwner owner, Guid propertyId)
        {
            if (propertyId == Guid.Empty)
                return null;

            var contact = await GetOwnerContactAsync(owner);
            if (contact == null)
                return null;

            var property = await _propertyRepository.GetPropertyByIdAsync(propertyId, owner.OrganizationId);
            if (property == null)
                return null;

            var ownerContactId = contact.ContactId;
            var isOwnerScoped =
                property.Owner1Id == ownerContactId ||
                property.Owner2Id == ownerContactId ||
                property.Owner3Id == ownerContactId;
            if (!isOwnerScoped)
                return null;

            return property;
        }
        #endregion
    }
}
