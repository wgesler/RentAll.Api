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
            return BadRequest("Contact ID is required");

        try
        {
            var contact = await GetAuthorizedContactAsync(contactId);
            if (contact == null)
                return NotFound("Contact not found");

            var cards = await _contactRepository.GetContactCardsByContactIdAsync(contact.ContactId, contact.OrganizationId);
            return Ok(cards.Select(card => new ContactCardResponseDto(card)).ToList());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting cards for contact {ContactId}", contactId);
            return ServerError("An error occurred while retrieving the contact's cards");
        }
    }

    [HttpGet("{contactId:guid}/card/{contactCardId:int}/pan")]
    public async Task<IActionResult> GetContactCardPanAsync(Guid contactId, int contactCardId)
    {
        if (contactId == Guid.Empty)
            return BadRequest("Contact ID is required");

        if (contactCardId <= 0)
            return BadRequest("Contact card ID is required");

        try
        {
            var contact = await GetAuthorizedContactAsync(contactId);
            if (contact == null)
                return NotFound("Contact not found");

            var existing = await GetContactsCardAsync(contact, contactCardId);
            if (existing == null)
                return NotFound("Contact card not found");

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
            return ServerError("An error occurred while retrieving the contact card number");
        }
    }
    #endregion

    #region Contact Card Post
    [HttpPost("{contactId:guid}/card")]
    public async Task<IActionResult> CreateContactCardAsync(Guid contactId, [FromBody] CreateContactCardDto dto)
    {
        if (contactId == Guid.Empty)
            return BadRequest("Contact ID is required");

        if (dto == null)
            return BadRequest("Contact card data is required");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid contact card data");

        try
        {
            var contact = await GetAuthorizedContactAsync(contactId);
            if (contact == null)
                return NotFound("Contact not found");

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
            return ServerError("An error occurred while creating the contact card");
        }
    }
    #endregion

    #region Contact Card Put
    [HttpPut("{contactId:guid}/card/{contactCardId:int}")]
    public async Task<IActionResult> UpdateContactCardAsync(Guid contactId, int contactCardId, [FromBody] UpdateContactCardDto dto)
    {
        if (contactId == Guid.Empty)
            return BadRequest("Contact ID is required");

        if (contactCardId <= 0)
            return BadRequest("Contact card ID is required");

        if (dto == null)
            return BadRequest("Contact card data is required");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid contact card data");

        if (dto.ContactCardId != contactCardId)
            return BadRequest("ContactCardId does not match route");

        try
        {
            var contact = await GetAuthorizedContactAsync(contactId);
            if (contact == null)
                return NotFound("Contact not found");

            var existing = await GetContactsCardAsync(contact, contactCardId);
            if (existing == null)
                return NotFound("Contact card not found");

            var updated = await UpdateContactCardInternalAsync(contact.OrganizationId, contact.OfficeId, dto, existing);
            return Ok(new ContactCardResponseDto(updated));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating contact card {ContactCardId} for contact {ContactId}", contactCardId, contactId);
            return ServerError("An error occurred while updating the contact card");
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
            return BadRequest("Contact ID is required");

        if (contactCardId <= 0)
            return BadRequest("Contact card ID is required");

        try
        {
            var contact = await GetAuthorizedContactAsync(contactId);
            if (contact == null)
                return NotFound("Contact not found");

            var card = await GetContactsCardAsync(contact, contactCardId);
            if (card == null)
                return NotFound("Contact card not found");

            await _contactRepository.SetDefaultContactCardAsync(contactCardId, contact.ContactId, contact.OrganizationId);
            var cards = await _contactRepository.GetContactCardsByContactIdAsync(contact.ContactId, contact.OrganizationId);
            return Ok(cards.Select(item => new ContactCardResponseDto(item)).ToList());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting default card {ContactCardId} for contact {ContactId}", contactCardId, contactId);
            return ServerError("An error occurred while setting the default card");
        }
    }

    /// <summary>Turns the credit card surcharge off (true) or back on (false) for one card; returns the contact's cards.</summary>
    [HttpPut("{contactId:guid}/card/{contactCardId:int}/disable-surcharge/{disableSurcharge:bool}")]
    public async Task<IActionResult> SetContactCardDisableSurchargeAsync(Guid contactId, int contactCardId, bool disableSurcharge)
    {
        if (contactId == Guid.Empty)
            return BadRequest("Contact ID is required");

        if (contactCardId <= 0)
            return BadRequest("Contact card ID is required");

        try
        {
            var contact = await GetAuthorizedContactAsync(contactId);
            if (contact == null)
                return NotFound("Contact not found");

            var card = await GetContactsCardAsync(contact, contactCardId);
            if (card == null)
                return NotFound("Contact card not found");

            await _contactRepository.SetContactCardDisableSurchargeAsync(contactCardId, contact.OrganizationId, disableSurcharge);
            var cards = await _contactRepository.GetContactCardsByContactIdAsync(contact.ContactId, contact.OrganizationId);
            return Ok(cards.Select(item => new ContactCardResponseDto(item)).ToList());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting disable surcharge on card {ContactCardId} for contact {ContactId}", contactCardId, contactId);
            return ServerError("An error occurred while updating the card");
        }
    }
    #endregion

    #region Contact Card Delete
    [HttpDelete("{contactId:guid}/card/{contactCardId:int}")]
    public async Task<IActionResult> DeleteContactCardAsync(Guid contactId, int contactCardId)
    {
        if (contactId == Guid.Empty)
            return BadRequest("Contact ID is required");

        if (contactCardId <= 0)
            return BadRequest("Contact card ID is required");

        try
        {
            var contact = await GetAuthorizedContactAsync(contactId);
            if (contact == null)
                return NotFound("Contact not found");

            var existing = await GetContactsCardAsync(contact, contactCardId);
            if (existing == null)
                return NotFound("Contact card not found");

            await _contactRepository.DeleteContactCardByIdAsync(contactCardId, contact.OrganizationId, existing.OfficeId);
            if (contact.ContactCardId == contactCardId)
            {
                // The default was removed: the newest remaining card takes over, or the contact has no card.
                contact.ContactCardId = null;
                contact.ModifiedBy = CurrentUser;
                await _contactRepository.UpdateByIdAsync(contact);
                await _contactCardStore.PromoteNewestCardAsync(contact);
            }
            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting contact card {ContactCardId} for contact {ContactId}", contactCardId, contactId);
            return ServerError("An error occurred while deleting the contact card");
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

    /// <summary>One of the contact's cards: linked to the contact, or its default (cards saved before multiple cards).</summary>
    private async Task<ContactCard?> GetContactsCardAsync(Contact contact, int contactCardId)
    {
        var card = await _contactRepository.GetContactCardByIdAsync(contactCardId, contact.OrganizationId, contact.OfficeId);
        if (card == null)
            return null;
        return card.ContactId == contact.ContactId || contact.ContactCardId == contactCardId ? card : null;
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

    private async Task<int?> ResolveSavedContactCardIdAsync(Guid organizationId, int officeId, int? existingCardId, int? requestedCardId, UpsertContactCardDto? card)
    {
        // Without card details the default stays as it is: only Make Default changes it, so a stale card ID on the
        // contact form can't switch it back.
        var cardId = card != null
            ? await SyncContactCardAsync(organizationId, officeId, existingCardId, card)
            : existingCardId is > 0 ? existingCardId : requestedCardId is > 0 ? requestedCardId : null;

        if (cardId is not > 0)
            return null;

        var saved = await _contactRepository.GetContactCardByIdAsync(cardId.Value, organizationId, officeId);
        if (saved != null)
            return cardId;

        _logger.LogInformation("[ContactSaveTrace] Step=DropMissingCard ContactCardId={ContactCardId} OfficeId={OfficeId}", cardId, officeId);
        return null;
    }

    private async Task<int?> SyncContactCardAsync(Guid organizationId, int officeId, int? existingCardId, UpsertContactCardDto? card)
    {
        if (card == null)
            return existingCardId is > 0 ? existingCardId : null;

        var cardId = card.ContactCardId is > 0 ? card.ContactCardId : existingCardId;
        if (card.IsEmpty())
        {
            if (cardId is > 0)
                await _contactRepository.DeleteContactCardByIdAsync(cardId.Value, organizationId, officeId);

            return null;
        }

        if (cardId is > 0)
        {
            var existing = await _contactRepository.GetContactCardByIdAsync(cardId.Value, organizationId, officeId);
            if (existing == null)
                return existingCardId;

            var updateDto = new UpdateContactCardDto { ContactCardId = cardId.Value, CardTypeId = card.CardTypeId, CardName = card.CardName, CardNumber = card.CardNumber };
            var updated = await UpdateContactCardInternalAsync(organizationId, officeId, updateDto, existing);
            return updated.ContactCardId;
        }

        var createDto = new CreateContactCardDto { CardTypeId = card.CardTypeId, CardName = card.CardName, CardNumber = card.CardNumber };
        var created = await CreateContactCardInternalAsync(organizationId, officeId, createDto);
        return created.ContactCardId;
    }

    // ContactCardStore skips encryption when the office's payment integration is Number.
    private Task<ContactCard> CreateContactCardInternalAsync(Guid organizationId, int officeId, CreateContactCardDto dto, Guid? contactId = null)
    {
        var model = dto.ToModel(organizationId, officeId);
        model.ContactId = contactId;
        return _contactCardStore.CreateAsync(model, model.CardNumber);
    }

    private Task<ContactCard> UpdateContactCardInternalAsync(Guid organizationId, int officeId, UpdateContactCardDto dto, ContactCard existing)
    {
        var model = dto.ToModel(organizationId, officeId);
        return _contactCardStore.UpdateAsync(model, dto.CardNumber, existing);
    }
    #endregion
}
