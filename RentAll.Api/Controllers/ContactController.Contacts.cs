using RentAll.Api.Dtos.Contacts;

namespace RentAll.Api.Controllers
{
    public partial class ContactController
    {
        #region Get
        [HttpGet]
        public async Task<IActionResult> GetContactsByOfficeIdAsync()
        {
            try
            {
                var contacts = await _contactRepository.GetContactsByOfficeIdAsync(CurrentOrganizationId, CurrentOfficeAccess);
                var response = contacts.Select(c => new ContactResponseDto(c));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all contacts");
                return ServerError("An error occurred while retrieving contacts");
            }
        }

        [HttpGet("organization/{organizationId}")]
        public async Task<IActionResult> GetContactsByOrganizationIdAsync(Guid organizationId)
        {
            if (!IsSuperAdmin())
                return Unauthorized("Only SuperAdmin can retrieve contacts by organization.");

            if (organizationId == Guid.Empty)
                return BadRequest("Organization ID is required");

            try
            {
                var contacts = await _contactRepository.GetContactsByOrganizationIdAsync(organizationId);
                var response = contacts.Select(c => new ContactResponseDto(c));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting contacts for organization {OrganizationId}", organizationId);
                return ServerError("An error occurred while retrieving contacts");
            }
        }

        [HttpGet("type/{contactTypeId}")]
        public async Task<IActionResult> GetContactsByContactTypeIdAsync(int contactTypeId)
        {
            try
            {
                var contacts = await _contactRepository.GetContactsByContactTypeIdAsync(contactTypeId, CurrentOrganizationId);
                var response = contacts.Select(c => new ContactResponseDto(c));
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting contacts by ContactTypeId: {ContactTypeId}", contactTypeId);
                return ServerError("An error occurred while retrieving contacts");
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetContactById(Guid id)
        {
            if (id == Guid.Empty)
                return BadRequest("Contact ID is required");

            if (CurrentOrganizationId == SuperAdminOrganizationId && !IsSuperAdmin())
                return Unauthorized("Only SuperAdmin can retrieve contacts across organizations.");

            try
            {
                var contact = IsSuperAdmin() ? await _contactRepository.GetContactByIdAsync(id) : await _contactRepository.GetContactByIdsAsync(id, CurrentOrganizationId);
                if (contact == null)
                    return NotFound("Contact not found");

                // Get the office name for file storage path
                var office = await _organizationRepository.GetOfficeByIdAsync(contact.OfficeId, contact.OrganizationId);
                var officeName = office != null ? office.Name : null;

                // Get W9 and Insurance file details if paths are available
                var response = new ContactResponseDto(contact);
                response.W9FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(contact.OrganizationId, officeName, contact.W9Path, ImageType.W9Forms);
                response.InsuranceFileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(contact.OrganizationId, officeName, contact.InsurancePath, ImageType.Insurances);
                response.DocumentFrontFileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(contact.OrganizationId, officeName, contact.DocumentFront, ImageType.OwnerDocuments);
                response.DocumentBackFileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(contact.OrganizationId, officeName, contact.DocumentBack, ImageType.OwnerDocuments);
                await AttachContactCardAsync(response, contact);
                await AttachContactBankAsync(response, contact);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting contact by ID: {ContactId}", id);
                return ServerError("An error occurred while retrieving the contact");
            }
        }
        #endregion

        #region Post
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateContactDto dto)
        {
            if (dto == null)
                return BadRequest("Contact data is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid || !IsValidEmail(dto.Email))
                return BadRequest(errorMessage ?? "Invalid request data");

            try
            {
                // Get a new Contact code
                var code = await _contactManager.GenerateContactCodeAsync(dto.OrganizationId, dto.EntityTypeId);
                var contact = dto.ToModel(code, CurrentUser);

                // Get the office name for file storage path
                var office = await _organizationRepository.GetOfficeByIdAsync(dto.OfficeId, dto.OrganizationId);
                var officeName = office != null ? office.Name : null;

                contact.W9Path = await _fileAttachmentHelper.SaveImageIfPresentAsync(dto.OrganizationId, officeName, dto.W9FileDetails, ImageType.W9Forms);
                contact.InsurancePath = await _fileAttachmentHelper.SaveImageIfPresentAsync(dto.OrganizationId, officeName, dto.InsuranceFileDetails, ImageType.Insurances);
                contact.DocumentFront = await _fileAttachmentHelper.SaveImageIfPresentAsync(dto.OrganizationId, officeName, dto.DocumentFrontFileDetails, ImageType.OwnerDocuments);
                contact.DocumentBack = await _fileAttachmentHelper.SaveImageIfPresentAsync(dto.OrganizationId, officeName, dto.DocumentBackFileDetails, ImageType.OwnerDocuments);
                contact.ContactCardId = await SyncContactCardAsync(dto.OrganizationId, dto.OfficeId, null, dto.ContactCard);
                contact.ContactBankId = await SyncContactBankAsync(dto.OrganizationId, dto.OfficeId, null, dto.ContactBank);

                var createdContact = await _contactRepository.CreateAsync(contact);
                await _contactCardStore.SyncDefaultCardAsync(createdContact);
                var afterLogin = await _contactManager.GenerateLoginForOwnerContact(createdContact, CurrentUser);
                var response = new ContactResponseDto(afterLogin);

                response.W9FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(afterLogin.OrganizationId, null, afterLogin.W9Path, ImageType.W9Forms);
                response.InsuranceFileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(afterLogin.OrganizationId, null, afterLogin.InsurancePath, ImageType.Insurances);
                response.DocumentFrontFileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(afterLogin.OrganizationId, null, afterLogin.DocumentFront, ImageType.OwnerDocuments);
                response.DocumentBackFileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(afterLogin.OrganizationId, null, afterLogin.DocumentBack, ImageType.OwnerDocuments);
                await AttachContactCardAsync(response, afterLogin);
                await AttachContactBankAsync(response, afterLogin);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating contact");
                return ServerError("An error occurred while creating the contact");
            }
        }
        #endregion

        #region Put
        [HttpPut]
        public async Task<IActionResult> Update([FromBody] UpdateContactDto dto)
        {
            if (dto == null)
                return BadRequest("Contact data is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid || !IsValidEmail(dto.Email))
                return BadRequest(errorMessage ?? "Invalid request data");

            try
            {
                if (CurrentOrganizationId == SuperAdminOrganizationId && !IsSuperAdmin())
                    return Unauthorized("Only SuperAdmin can update contacts across organizations.");

                if (!IsSuperAdmin() && dto.OrganizationId != CurrentOrganizationId)
                    return Unauthorized("You are not authorized to update contacts for this organization.");

                var existing = IsSuperAdmin()
                    ? await _contactRepository.GetContactByIdAsync(dto.ContactId)
                    : await _contactRepository.GetContactByIdsAsync(dto.ContactId, dto.OrganizationId);
                if (existing == null)
                    return NotFound("Contact not found");

                // Check if ContactCode is being changed
                if (existing.ContactCode != dto.ContactCode)
                    return BadRequest("Contact Code cannot change");

                var contact = dto.ToModel(CurrentUser);
                contact.UserId = dto.UserId ?? existing.UserId;
                contact.OwnerLeadId = dto.OwnerLeadId ?? existing.OwnerLeadId;

                // Get the office name for file storage path
                var office = await _organizationRepository.GetOfficeByIdAsync(dto.OfficeId, dto.OrganizationId);
                var officeName = office != null ? office.Name : null;

                contact.W9Path = await _fileAttachmentHelper.ResolveImagePathForUpdateAsync(dto.OrganizationId, officeName, dto.W9FileDetails, ImageType.W9Forms, existing.W9Path, dto.W9Path);
                contact.InsurancePath = await _fileAttachmentHelper.ResolveImagePathForUpdateAsync(dto.OrganizationId, officeName, dto.InsuranceFileDetails, ImageType.Insurances, existing.InsurancePath, dto.InsurancePath);
                contact.DocumentFront = await _fileAttachmentHelper.ResolveImagePathForUpdateAsync(dto.OrganizationId, officeName, dto.DocumentFrontFileDetails, ImageType.OwnerDocuments, existing.DocumentFront, dto.DocumentFront);
                contact.DocumentBack = await _fileAttachmentHelper.ResolveImagePathForUpdateAsync(dto.OrganizationId, officeName, dto.DocumentBackFileDetails, ImageType.OwnerDocuments, existing.DocumentBack, dto.DocumentBack);
                contact.ContactCardId = await ResolveSavedContactCardIdAsync(dto.OrganizationId, dto.OfficeId, existing.ContactCardId, dto.ContactCardId, dto.ContactCard);
                contact.ContactBankId = await SyncContactBankAsync(dto.OrganizationId, dto.OfficeId, existing.ContactBankId, dto.ContactBank);

                var updatedContact = await _contactRepository.UpdateByIdAsync(contact);
                await _contactCardStore.SyncDefaultCardAsync(updatedContact);
                var response = new ContactResponseDto(updatedContact);

                response.W9FileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(updatedContact.OrganizationId, null, updatedContact.W9Path, ImageType.W9Forms);
                response.InsuranceFileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(updatedContact.OrganizationId, null, updatedContact.InsurancePath, ImageType.Insurances);
                response.DocumentFrontFileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(updatedContact.OrganizationId, null, updatedContact.DocumentFront, ImageType.OwnerDocuments);
                response.DocumentBackFileDetails = await _fileAttachmentHelper.GetImageDetailsForResponseAsync(updatedContact.OrganizationId, null, updatedContact.DocumentBack, ImageType.OwnerDocuments);
                await AttachContactCardAsync(response, updatedContact);
                await AttachContactBankAsync(response, updatedContact);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating contact: {ContactId}", dto.ContactId);
                return ServerError("An error occurred while updating the contact");
            }
        }

        [HttpPost("append-property-code")]
        public async Task<IActionResult> AppendPropertyCodeToContacts([FromBody] AppendPropertyCodeToContactsDto dto)
        {
            if (dto == null)
                return BadRequest("Append property code data is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data");

            try
            {
                var normalizedPropertyCode = dto.PropertyCode.Trim();
                var requestedContactIds = dto.ContactIds.Where(contactId => contactId != Guid.Empty).Distinct().ToHashSet();
                if (requestedContactIds.Count == 0)
                    return Ok(new AppendPropertyCodeToContactsResponseDto { RequestedCount = 0, UpdatedCount = 0, SkippedCount = 0 });

                var accessibleContacts = (await _contactRepository.GetContactsByOfficeIdAsync(CurrentOrganizationId, CurrentOfficeAccess)).Where(contact => requestedContactIds.Contains(contact.ContactId)).ToList();
                var updatedCount = 0;

                foreach (var contact in accessibleContacts)
                {
                    var existingCodes = (contact.Properties ?? []).Select(code => (code ?? string.Empty).Trim()).Where(code => code.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                    if (existingCodes.Any(code => code.Equals(normalizedPropertyCode, StringComparison.OrdinalIgnoreCase)))
                        continue;

                    existingCodes.Add(normalizedPropertyCode);
                    contact.Properties = existingCodes;
                    contact.ModifiedBy = CurrentUser;

                    await _contactRepository.UpdateByIdAsync(contact);
                    updatedCount++;
                }

                return Ok(new AppendPropertyCodeToContactsResponseDto
                {
                    RequestedCount = requestedContactIds.Count,
                    UpdatedCount = updatedCount,
                    SkippedCount = requestedContactIds.Count - updatedCount
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error appending property code to contacts");
                return ServerError("An error occurred while updating contact property links");
            }
        }

        [HttpPut("by-lead")]
        public async Task<IActionResult> GetContactByLeadAsync([FromBody] UpdateLeadOwnerDto dto)
        {
            if (dto == null)
                return BadRequest("Lead owner data is required");

            var (isValid, errorMessage) = dto.IsValid(CurrentOfficeAccess);
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid lead owner data");

            try
            {
                var contact = await _contactRepository.GetContactByLeadAsync(CurrentOrganizationId, CurrentOfficeAccess, dto.OwnerId, dto.FirstName, dto.LastName, dto.Address);
                if (contact == null)
                {
                    var normalizedEmail = string.IsNullOrWhiteSpace(dto.Email) ? string.Empty : dto.Email.Trim();
                    var code = await _contactManager.GenerateContactCodeAsync(CurrentOrganizationId, (int)EntityType.Owner);
                    var createdContact = await _contactRepository.CreateAsync(new Contact
                    {
                        OwnerLeadId = dto.OwnerId,
                        OrganizationId = CurrentOrganizationId,
                        OfficeId = dto.OfficeId,
                        OfficeAccess = new List<int> { dto.OfficeId },
                        ContactCode = code,
                        EntityType = EntityType.Owner,
                        OwnerType = OwnerType.Individual,
                        Properties = new List<string>(),
                        FirstName = dto.FirstName,
                        LastName = dto.LastName,
                        Address1 = null,
                        City = null,
                        State = null,
                        Zip = null,
                        Phone = dto.Phone,
                        Email = dto.Email,
                        Rating = 0,
                        IsInternational = false,
                        Markup = 0,
                        IsActive = true,
                        CreatedBy = CurrentUser
                    });

                    var afterLogin = await _contactManager.GenerateLoginForOwnerContact(createdContact, CurrentUser);
                    return Ok(new ContactResponseDto(afterLogin));
                }

                // If we've matched a contact to a lead, make sure information follows
                if (contact.OwnerLeadId == null)
                    contact.OwnerLeadId = dto.OwnerId;

                contact.ModifiedBy = CurrentUser;
                var updated = await _contactRepository.UpdateByIdAsync(contact);
                return Ok(new ContactResponseDto(updated));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting contact by lead");
                return ServerError("An error occurred while retrieving contact by lead");
            }
        }

        #endregion

        #region Owner Login
        [HttpPost("{contactId}/retrigger-owner-login")]
        public async Task<IActionResult> RetriggerOwnerLoginAsync(Guid contactId)
        {
            if (contactId == Guid.Empty)
                return BadRequest("Contact ID is required");

            try
            {
                var contact = await _contactRepository.GetContactByIdsAsync(contactId, CurrentOrganizationId);
                if (contact == null)
                    return NotFound("Contact not found");

                var updatedContact = await _contactManager.RetriggerLoginForOwnerContact(contact, CurrentUser);
                return Ok(new ContactResponseDto(updatedContact));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retriggering owner login for contact: {ContactId}", contactId);
                return ServerError("An error occurred while retriggering owner login");
            }
        }
        #endregion

        #region Delete
        [HttpDelete("{contactId}")]
        public async Task<IActionResult> DeleteContactByIdAsync(Guid contactId)
        {
            if (contactId == Guid.Empty)
                return BadRequest("Contact ID is required");

            try
            {
                // Check if contact exists then check/delete w9 and insurance files
                var existing = await _contactRepository.GetContactByIdsAsync(contactId, CurrentOrganizationId);
                if (existing != null)
                {
                    // Get the office name for file storage path
                    var office = await _organizationRepository.GetOfficeByIdAsync(existing.OfficeId, existing.OrganizationId);
                    var officeName = office != null ? office.Name : null;

                    if (!string.IsNullOrWhiteSpace(existing.W9Path))
                        await _fileService.DeleteImageAsync(existing.OrganizationId, officeName, existing.W9Path, ImageType.W9Forms);
                    if (!string.IsNullOrEmpty(existing.InsurancePath))
                        await _fileService.DeleteImageAsync(existing.OrganizationId, officeName, existing.InsurancePath, ImageType.Insurances);
                    if (!string.IsNullOrWhiteSpace(existing.DocumentFront))
                        await _fileService.DeleteImageAsync(existing.OrganizationId, officeName, existing.DocumentFront, ImageType.OwnerDocuments);
                    if (!string.IsNullOrWhiteSpace(existing.DocumentBack))
                        await _fileService.DeleteImageAsync(existing.OrganizationId, officeName, existing.DocumentBack, ImageType.OwnerDocuments);
                }

                await _contactRepository.DeleteContactByIdAsync(contactId, CurrentUser);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting contact: {ContactId}", contactId);
                return ServerError("An error occurred while deleting the contact");
            }
        }
        #endregion
    }
}
