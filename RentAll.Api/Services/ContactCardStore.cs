using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;

namespace RentAll.Api.Services;

/// <summary>
/// Saves contact cards. When the office's payment integration is Number, the card is held by Number:
/// only the last four (and Number's details) are kept here, and the number is never encrypted or decrypted.
/// </summary>
public class ContactCardStore
{
    private readonly IContactRepository _contactRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IEncryptionService _encryptionService;

    public ContactCardStore(IContactRepository contactRepository, IOrganizationRepository organizationRepository, IEncryptionService encryptionService)
    {
        _contactRepository = contactRepository;
        _organizationRepository = organizationRepository;
        _encryptionService = encryptionService;
    }

    public async Task<bool> OfficeStoresCardsExternallyAsync(Guid organizationId, int officeId)
    {
        var accountingOffice = await _organizationRepository.GetAccountingOfficeByIdAsync(organizationId, officeId);
        return accountingOffice?.PaymentIntegrationTypeId == (int)PaymentIntegrationType.Number;
    }

    /// <summary>Creates a card from a full number typed in by staff or an intake.</summary>
    public async Task<ContactCard> CreateAsync(ContactCard model, string cardNumber)
    {
        var external = await OfficeStoresCardsExternallyAsync(model.OrganizationId, model.OfficeId);
        model.LastFour = ExtractLastFour(cardNumber);
        model.IsExternallyStored = external;
        model.ExpirationDate = null;
        model.NumberConsentId = null;
        var encrypted = external ? null : await _encryptionService.EncryptAsync(cardNumber);
        return await _contactRepository.CreateContactCardAsync(model, encrypted);
    }

    /// <summary>
    /// Updates a card. A blank or masked number keeps the existing card; a new number replaces it,
    /// which also drops Number's token and expiration because they belonged to the old card.
    /// </summary>
    public async Task<ContactCard> UpdateAsync(ContactCard model, string? cardNumber, ContactCard existing)
    {
        if (string.IsNullOrWhiteSpace(cardNumber) || cardNumber.Contains('*', StringComparison.Ordinal))
        {
            model.LastFour = existing.LastFour;
            model.IsExternallyStored = existing.IsExternallyStored;
            model.ExpirationDate = existing.ExpirationDate;
            model.NumberConsentId = existing.NumberConsentId;
            var kept = existing.IsExternallyStored || string.IsNullOrWhiteSpace(existing.CardNumber)
                ? null
                : Convert.FromBase64String(existing.CardNumber);
            return await _contactRepository.UpdateContactCardByIdAsync(model, kept);
        }

        var external = await OfficeStoresCardsExternallyAsync(model.OrganizationId, model.OfficeId);
        model.LastFour = ExtractLastFour(cardNumber);
        model.IsExternallyStored = external;
        model.ExpirationDate = null;
        model.NumberConsentId = null;
        var encrypted = external ? null : await _encryptionService.EncryptAsync(cardNumber);
        return await _contactRepository.UpdateContactCardByIdAsync(model, encrypted);
    }

    /// <summary>
    /// Saves the card Number kept on file as one of the contact's cards. A card Number already gave us (same
    /// consent) is updated; any other card is added. The default only changes when staff choose a new one, except
    /// that a contact's first card becomes its default so there is always a card to charge.
    /// </summary>
    public async Task<ContactCard> SaveNumberCardAsync(Contact contact, ContactCard numberCard, Guid modifiedBy)
    {
        numberCard.OrganizationId = contact.OrganizationId;
        numberCard.OfficeId = contact.OfficeId;
        numberCard.IsExternallyStored = true;
        numberCard.ContactId = contact.ContactId;

        var cards = (await _contactRepository.GetContactCardsByContactIdAsync(contact.ContactId, contact.OrganizationId)).ToList();
        var sameConsent = numberCard.NumberConsentId is > 0
            ? cards.FirstOrDefault(card => card.NumberConsentId == numberCard.NumberConsentId)
            : null;

        ContactCard saved;
        if (sameConsent != null)
        {
            numberCard.ContactCardId = sameConsent.ContactCardId;
            numberCard.OfficeId = sameConsent.OfficeId;
            saved = await _contactRepository.UpdateContactCardByIdAsync(numberCard, null);
        }
        else
        {
            saved = await _contactRepository.CreateContactCardAsync(numberCard, null);
        }

        // The current default may not be linked to the contact yet (cards saved before multiple cards): check the card itself.
        var hasDefault = contact.ContactCardId is > 0
            && (cards.Any(card => card.ContactCardId == contact.ContactCardId)
                || await _contactRepository.GetContactCardByIdAsync(contact.ContactCardId.Value, contact.OrganizationId, contact.OfficeId) != null);
        if (!hasDefault)
        {
            await _contactRepository.SetDefaultContactCardAsync(saved.ContactCardId, contact.ContactId, contact.OrganizationId);
            contact.ContactCardId = saved.ContactCardId;
            saved.IsDefault = true;
        }
        return saved;
    }

    /// <summary>
    /// Keeps the contact's default card linked and flagged after a save that set Contact.ContactCardId directly
    /// (the contact screen's card fields, intakes).
    /// </summary>
    public async Task SyncDefaultCardAsync(Contact contact)
    {
        if (contact.ContactCardId is > 0)
        {
            await _contactRepository.SetDefaultContactCardAsync(contact.ContactCardId.Value, contact.ContactId, contact.OrganizationId);
            return;
        }
        await PromoteNewestCardAsync(contact);
    }

    /// <summary>
    /// After the default card is removed: the newest remaining card becomes the default, or the contact has none.
    /// </summary>
    public async Task PromoteNewestCardAsync(Contact contact)
    {
        var newest = (await _contactRepository.GetContactCardsByContactIdAsync(contact.ContactId, contact.OrganizationId))
            .OrderByDescending(card => card.ContactCardId)
            .FirstOrDefault();
        if (newest != null)
        {
            await _contactRepository.SetDefaultContactCardAsync(newest.ContactCardId, contact.ContactId, contact.OrganizationId);
            contact.ContactCardId = newest.ContactCardId;
        }
    }

    public static string ExtractLastFour(string? cardNumber)
    {
        var digits = new string((cardNumber ?? string.Empty).Where(char.IsDigit).ToArray());
        return digits.Length <= 4 ? digits : digits[^4..];
    }
}
