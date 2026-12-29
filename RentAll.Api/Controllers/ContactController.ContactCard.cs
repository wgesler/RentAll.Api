using RentAll.Api.Dtos.Contacts;
using RentAll.Api.Dtos.Contacts.ContactCards;

namespace RentAll.Api.Controllers;

public partial class ContactController
{
    #region Contact Card Get
    /// <summary>All of the contact's cards, default first, then newest.</summary>
    [HttpGet("{contactId:guid}/cards")]
    public async Task<IActionResult> GetContactCardsAsync(Guid contactId)
    {
        if (contactId == Guid.Empty)
            return BadRequest("Contact is required.");

        try
        {
            var contact = await GetAuthorizedContactAsync(contactId);
            if (contact == null)
                return NotFound("The contact could not be found. Please refresh the page and try again.");

            var cards = await _contactRepository.GetContactCardsByContactIdAsync(contact.ContactId, contact.OrganizationId);
            return Ok(cards.Select(card => new ContactCardResponseDto(card)).ToList());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting cards for contact {ContactId}", contactId);
            return ServerError("The cards could not be loaded.");
        }
    }

    [HttpGet("{contactId:guid}/card/{contactCardId:int}/pan")]
    public async Task<IActionResult> GetContactCardPanAsync(Guid contactId, int contactCardId)
    {
        if (contactId == Guid.Empty)
            return BadRequest("Contact is required.");

        if (contactCardId <= 0)
            return BadRequest("Contact card is required.");

        try
        {
            var contact = await GetAuthorizedContactAsync(contactId);
            if (contact == null)
                return NotFound("The contact could not be found. Please refresh the page and try again.");

            var existing = await _contactManager.GetContactCardForContactAsync(contact, contactCardId);
            if (existing == null)
                return NotFound("The contact card could not be found. Please refresh the page and try again.");

            // Cards held by Number have no number here to decrypt.
            if (existing.IsExternallyStored || string.IsNullOrWhiteSpace(existing.CardNumber))
                return Ok(new ContactCardPanResponseDto(string.Empty));

            var cipherBytes = Convert.FromBase64String(existing.CardNumber);
            var cardNumber = await _encryptionService.DecryptAsync(cipherBytes);
            return Ok(new ContactCardPanResponseDto(cardNumber));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting contact card PAN {ContactCardId} for contact {ContactId}", contactCardId, contactId);
            return ServerError("The card number could not be loaded.");
        }
    }
    #endregion

    #region Contact Card Post
    [HttpPost("{contactId:guid}/card")]
    public async Task<IActionResult> CreateContactCardAsync(Guid contactId, [FromBody] CreateContactCardDto dto)
    {
        if (contactId == Guid.Empty)
            return BadRequest("Contact is required.");

        if (dto == null)
            return BadRequest("Contact card information is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid contact card data.");

        try
        {
            var contact = await GetAuthorizedContactAsync(contactId);
            if (contact == null)
                return NotFound("The contact could not be found. Please refresh the page and try again.");

            // Adds a card; it becomes the default only if the contact has none. Make Default changes the default.
            var created = await CreateContactCardInternalAsync(contact.OrganizationId, contact.OfficeId, dto, contact.ContactId);
            var hasDefault = contact.ContactCardId is > 0
                && await _contactRepository.GetContactCardByIdAsync(contact.ContactCardId.Value, contact.OrganizationId, contact.OfficeId) != null;
            if (!hasDefault)
            {
                await _contactRepository.SetDefaultContactCardAsync(created.ContactCardId, contact.ContactId, contact.OrganizationId);
                created.IsDefault = true;
            }
            return Ok(new ContactCardResponseDto(created));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating contact card for contact {ContactId}", contactId);
            return ServerError("The card could not be saved.");
        }
    }
    #endregion

    #region Contact Card Put
    [HttpPut("{contactId:guid}/card/{contactCardId:int}")]
    public async Task<IActionResult> UpdateContactCardAsync(Guid contactId, int contactCardId, [FromBody] UpdateContactCardDto dto)
    {
        if (contactId == Guid.Empty)
            return BadRequest("Contact is required.");

        if (contactCardId <= 0)
            return BadRequest("Contact card is required.");

        if (dto == null)
            return BadRequest("Contact card information is required.");

        var (isValid, errorMessage) = dto.IsValid(contactCardId);
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid contact card data.");

        try
        {
            var contact = await GetAuthorizedContactAsync(contactId);
            if (contact == null)
                return NotFound("The contact could not be found. Please refresh the page and try again.");

            var existing = await _contactManager.GetContactCardForContactAsync(contact, contactCardId);
            if (existing == null)
                return NotFound("The contact card could not be found. Please refresh the page and try again.");

            var updated = await UpdateContactCardInternalAsync(contact.OrganizationId, contact.OfficeId, dto, existing);
            return Ok(new ContactCardResponseDto(updated));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating contact card {ContactCardId} for contact {ContactId}", contactCardId, contactId);
            return ServerError("The card could not be updated.");
        }
    }

    /// <summary>
    /// Make Default: the only way the default changes. Flags this card, clears the contact's other cards, and
    /// points Contact.ContactCardId to it.
    /// </summary>
    [HttpPut("{contactId:guid}/card/{contactCardId:int}/default")]
    public async Task<IActionResult> SetDefaultContactCardAsync(Guid contactId, int contactCardId)
    {
        if (contactId == Guid.Empty)
            return BadRequest("Contact is required.");

        if (contactCardId <= 0)
            return BadRequest("Contact card is required.");

        try
        {
            var contact = await GetAuthorizedContactAsync(contactId);
            if (contact == null)
                return NotFound("The contact could not be found. Please refresh the page and try again.");

            var card = await _contactManager.GetContactCardForContactAsync(contact, contactCardId);
            if (card == null)
                return NotFound("The contact card could not be found. Please refresh the page and try again.");

            await _contactRepository.SetDefaultContactCardAsync(contactCardId, contact.ContactId, contact.OrganizationId);
            var cards = await _contactRepository.GetContactCardsByContactIdAsync(contact.ContactId, contact.OrganizationId);
            return Ok(cards.Select(item => new ContactCardResponseDto(item)).ToList());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting default card {ContactCardId} for contact {ContactId}", contactCardId, contactId);
            return ServerError("The default card could not be changed.");
        }
    }

    /// <summary>Turns the credit card surcharge off (true) or back on (false) for one card; returns the contact's cards.</summary>
    [HttpPut("{contactId:guid}/card/{contactCardId:int}/disable-surcharge/{disableSurcharge:bool}")]
    public async Task<IActionResult> SetContactCardDisableSurchargeAsync(Guid contactId, int contactCardId, bool disableSurcharge)
    {
        if (contactId == Guid.Empty)
            return BadRequest("Contact is required.");

        if (contactCardId <= 0)
            return BadRequest("Contact card is required.");

        try
        {
            var contact = await GetAuthorizedContactAsync(contactId);
            if (contact == null)
                return NotFound("The contact could not be found. Please refresh the page and try again.");

            var card = await _contactManager.GetContactCardForContactAsync(contact, contactCardId);
            if (card == null)
                return NotFound("The contact card could not be found. Please refresh the page and try again.");

            await _contactRepository.SetContactCardDisableSurchargeAsync(contactCardId, contact.OrganizationId, disableSurcharge);
            var cards = await _contactRepository.GetContactCardsByContactIdAsync(contact.ContactId, contact.OrganizationId);
            return Ok(cards.Select(item => new ContactCardResponseDto(item)).ToList());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting disable surcharge on card {ContactCardId} for contact {ContactId}", contactCardId, contactId);
            return ServerError("The card could not be updated.");
        }
    }
    #endregion

    #region Contact Card Delete
    [HttpDelete("{contactId:guid}/card/{contactCardId:int}")]
    public async Task<IActionResult> DeleteContactCardAsync(Guid contactId, int contactCardId)
    {
        if (contactId == Guid.Empty)
            return BadRequest("Contact is required.");

        if (contactCardId <= 0)
            return BadRequest("Contact card is required.");

        try
        {
            var contact = await GetAuthorizedContactAsync(contactId);
            if (contact == null)
                return NotFound("The contact could not be found. Please refresh the page and try again.");

            var existing = await _contactManager.GetContactCardForContactAsync(contact, contactCardId);
            if (existing == null)
                return NotFound("The contact card could not be found. Please refresh the page and try again.");

            await _contactRepository.DeleteContactCardByIdAsync(contactCardId, contact.OrganizationId, existing.OfficeId);
            if (contact.ContactCardId == contactCardId)
            {
                // The default was removed: the newest remaining card takes over, or the contact has no card.
                contact.ContactCardId = null;
                contact.ModifiedBy = CurrentUser;
                await _contactRepository.UpdateByIdAsync(contact);
                await _contactManager.PromoteNewestCardAsync(contact);
            }
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting contact card {ContactCardId} for contact {ContactId}", contactCardId, contactId);
            return ServerError("The card could not be deleted.");
        }
    }
    #endregion

    #region Contact Card Private Methods
    private async Task<Contact?> GetAuthorizedContactAsync(Guid contactId)
    {
        if (CurrentOrganizationId == SuperAdminOrganizationId && !IsSuperAdmin())
            return null;

        return IsSuperAdmin()
            ? await _contactRepository.GetContactByIdAsync(contactId)
            : await _contactRepository.GetContactByIdsAsync(contactId, CurrentOrganizationId);
    }

    private async Task AttachContactCardAsync(ContactResponseDto response, Contact contact)
    {
        if (contact.ContactCardId is not > 0)
            return;

        var card = await _contactRepository.GetContactCardByIdAsync(contact.ContactCardId.Value, contact.OrganizationId, contact.OfficeId);
        if (card == null)
            return;

        response.ContactCardId = card.ContactCardId;
        response.ContactCard = new ContactCardResponseDto(card);
    }

    // ContactManager skips encryption when the office's payment integration is Number.
    private Task<ContactCard> CreateContactCardInternalAsync(Guid organizationId, int officeId, CreateContactCardDto dto, Guid? contactId = null)
    {
        var model = dto.ToModel(organizationId, officeId);
        model.ContactId = contactId;
        return _contactManager.CreateContactCardAsync(model, model.CardNumber);
    }

    private Task<ContactCard> UpdateContactCardInternalAsync(Guid organizationId, int officeId, UpdateContactCardDto dto, ContactCard existing)
    {
        var model = dto.ToModel(organizationId, officeId);
        return _contactManager.UpdateContactCardAsync(model, dto.CardNumber, existing);
    }
    #endregion
}
