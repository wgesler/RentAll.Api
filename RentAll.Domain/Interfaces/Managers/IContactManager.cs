using RentAll.Domain.Enums;
using RentAll.Domain.Models;

namespace RentAll.Domain.Interfaces.Managers
{
    public interface IContactManager
    {
        Task<string> GenerateContactCodeAsync(Guid organizationId, int contactTypeId);

        Task<Contact> GenerateLoginForOwnerContact(Contact contact, Guid createdBy);
        Task<Contact> RetriggerLoginForOwnerContact(Contact contact, Guid currentUser);

        Task<bool> OfficeStoresCardsExternallyAsync(Guid organizationId, int officeId);
        Task<ContactCard> CreateContactCardAsync(ContactCard model, string cardNumber);
        Task<ContactCard> UpdateContactCardAsync(ContactCard model, string? cardNumber, ContactCard existing);
        Task<ContactCard> SaveNumberCardAsync(Contact contact, ContactCard numberCard, Guid modifiedBy);
        Task SyncDefaultCardAsync(Contact contact);
        Task PromoteNewestCardAsync(Contact contact);

        Task<ContactBank> UpsertContactBankAsync(Guid organizationId, int officeId, int? existingBankId, ContactBank model, string? accountNumber);
        Task<ContactBank> SaveContactBankAsync(Contact contact, ContactBank model, string? accountNumber, Guid modifiedBy);
        Task ApplyExternalContactBankAsync(Contact contact, string? bankName, string? routingNumber, string? accountNumber, int? bankAccountTypeId, string? nameOnAccount, Guid modifiedBy);
        Task DeleteContactBankAsync(Contact contact, Guid modifiedBy);
        Task<string> RevealAccountNumberAsync(Contact contact);

        Task<(Contact? Contact, string? ErrorMessage)> FindExistingExternalContactAsync(ExternalContact externalContact, EntityType entityType, Guid organizationId, int officeId, string fieldLabel);
        Task<(bool Success, bool Updated, Contact? Contact, string? ErrorMessage)> UpsertExternalOwnerAsync(ExternalContact owner, Guid organizationId, int officeId, Guid currentUser, string fieldLabel);
        Task<(bool Success, bool Updated, Contact? Contact, string? ErrorMessage)> UpsertExternalContactAsync(ExternalContact externalContact, Guid organizationId, int officeId, Guid currentUser, string fieldLabel);
        Task<(bool Success, Guid? ContactId, string? ErrorMessage)> UpsertExternalVendorAsync(ExternalContact vendor, Guid organizationId, int officeId, Guid currentUser);
        Task<(bool Success, Guid? ContactId, string? ErrorMessage)> UpsertExternalReservationContactAsync(ExternalContact contact, EntityType entityType, string fieldLabel, Guid organizationId, int officeId, Guid currentUser);
        Task LinkPropertyToOwnersAsync(string propertyCode, Guid organizationId, Guid currentUser, IEnumerable<Guid?> ownerIds);
    }
}
