using RentAll.Domain.Models;

namespace RentAll.Domain.Interfaces.Repositories;

public interface IContactRepository
{
    #region Contacts
    Task<IEnumerable<Contact>> GetContactsByOfficeIdAsync(Guid organizationId, string officeAccess);
    Task<IEnumerable<Contact>> GetExternalContactsByOfficeAsync(Guid organizationId, int officeId);
    Task<IEnumerable<Contact>> GetContactsByOrganizationIdAsync(Guid organizationId);
    Task<IEnumerable<Contact>> GetContactsByContactTypeIdAsync(int contactTypeId, Guid organizationId);
    Task<Contact?> GetContactByIdAsync(Guid contactId);
    Task<Contact?> GetContactByIdsAsync(Guid contactId, Guid organizationId);
    Task<Contact?> GetContactByLeadAsync(Guid organizationId, string officeAccess, int? leadOwnerId, string? firstName, string? lastName, string? address);
    Task<Contact?> GetContactByEmailAsync(string email, Guid organizationId);
    Task<IReadOnlyList<Contact>> GetContactsByExternalRefNoAsync(Guid organizationId, string externalRefNo);
    Task<IReadOnlyList<Contact>> GetContactsByEmailAndEntityTypeAsync(Guid organizationId, string email, int entityTypeId);
    Task<Contact?> GetContactByContactCodeAsync(string contactCode, Guid organizationId);
    Task<bool> ExistsByContactCodeAsync(string contactCode, Guid organizationId);

    Task<Contact> CreateAsync(Contact contact);
    Task<Contact> UpdateByIdAsync(Contact contact);
    Task DeleteContactByIdAsync(Guid contactId, Guid modifiedBy);
    #endregion

    #region ContactCards
    Task<ContactCard?> GetContactCardByIdAsync(int contactCardId, Guid organizationId, int officeId);
    Task<ContactCard> CreateContactCardAsync(ContactCard contactCard, byte[]? encryptedCardNumber);
    Task<ContactCard> UpdateContactCardByIdAsync(ContactCard contactCard, byte[]? encryptedCardNumber);
    Task DeleteContactCardByIdAsync(int contactCardId, Guid organizationId, int officeId);
    /// <summary>The contact's cards, default first, then newest.</summary>
    Task<IEnumerable<ContactCard>> GetContactCardsByContactIdAsync(Guid contactId, Guid organizationId);
    /// <summary>Makes the card the contact's default: flags it, clears the others, sets Contact.ContactCardId.</summary>
    Task SetDefaultContactCardAsync(int contactCardId, Guid contactId, Guid organizationId);
    Task SetContactCardDisableSurchargeAsync(int contactCardId, Guid organizationId, bool disableSurcharge);
    #endregion

    #region ContactBanks
    Task<ContactBank?> GetContactBankByIdAsync(int contactBankId, Guid organizationId, int officeId);
    Task<ContactBank> CreateContactBankAsync(ContactBank contactBank, byte[]? encryptedAccountNumber);
    Task<ContactBank> UpdateContactBankByIdAsync(ContactBank contactBank, byte[]? encryptedAccountNumber);
    Task DeleteContactBankByIdAsync(int contactBankId, Guid organizationId, int officeId);
    #endregion
}
