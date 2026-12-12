using RentAll.Domain.Enums;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Leads;

namespace RentAll.Domain.Managers;

public partial class ContactManager
{
    #region External Contacts
    // Contacts sent by outside systems (external API): property owners and vendor, the contacts batch, and reservation contacts.
    // Callers validate the request first; these do the lookup, update or create, documents and bank account.

    /// <summary>
    /// The one lookup for every external contact (reservation contacts, contacts batch, property owners and vendor).
    /// externalRefNo given: match by externalRefNo and contact type. No match (or no externalRefNo): match by email and
    /// contact type. Still no match: a null contact with no error means create a new one. A person can be an owner and
    /// a tenant, as two contacts.
    /// </summary>
    public async Task<(Contact? Contact, string? ErrorMessage)> FindExistingExternalContactAsync(ExternalContact externalContact, EntityType entityType, Guid organizationId, int officeId, string fieldLabel)
    {
        var externalRefNo = externalContact.ExternalRefNo?.Trim();
        if (!string.IsNullOrWhiteSpace(externalRefNo))
        {
            var byExternalRefNo = (await _contactRepository.GetContactsByExternalRefNoAsync(organizationId, externalRefNo)).Where(contact => contact.EntityType == entityType).ToList();
            if (byExternalRefNo.Count > 1)
                return (null, $"{fieldLabel}.externalRefNo '{externalRefNo}' matches more than one {entityType} contact.");
            if (byExternalRefNo.Count == 1)
                return (byExternalRefNo[0], null);
        }

        var email = externalContact.Email?.Trim();
        if (string.IsNullOrWhiteSpace(email))
            return (null, null);

        var byEmail = await _contactRepository.GetContactsByEmailAndEntityTypeAsync(organizationId, email, (int)entityType);
        if (byEmail.Count > 1)
            return (null, $"{fieldLabel} email '{email}' matches more than one {entityType} contact.");
        return (byEmail.Count == 1 ? byEmail[0] : null, null);
    }

    public async Task<(bool Success, bool Updated, Contact? Contact, string? ErrorMessage)> UpsertExternalOwnerAsync(ExternalContact owner, Guid organizationId, int officeId, Guid currentUser, string fieldLabel)
    {
        var (existingContact, lookupError) = await FindExistingExternalContactAsync(owner, owner.ResolveEntityType(EntityType.Owner), organizationId, officeId, fieldLabel);
        if (lookupError != null)
            return (false, false, null, lookupError);

        if (existingContact != null)
        {
            owner.ApplyToExistingOwnerContact(existingContact, officeId, currentUser);
            var updateImageError = await StoreOwnerDocumentsAsync(owner, existingContact, organizationId, officeId, fieldLabel);
            if (updateImageError != null)
                return (false, false, null, updateImageError);
            var updatedContact = await _contactRepository.UpdateByIdAsync(existingContact);
            await ApplyExternalContactBankAsync(updatedContact, owner.BankName, owner.RoutingNumber, owner.AccountNumber, owner.BankAccountTypeId, owner.NameOnAccount, currentUser);
            return (true, true, updatedContact, null);
        }

        var createdType = owner.ResolveEntityType(EntityType.Owner);
        var code = await GenerateContactCodeAsync(organizationId, (int)createdType);
        var newOwner = owner.ToNewOwnerContactModel(organizationId, officeId, code, currentUser);
        var createImageError = await StoreOwnerDocumentsAsync(owner, newOwner, organizationId, officeId, fieldLabel);
        if (createImageError != null)
            return (false, false, null, createImageError);
        var createdContact = await _contactRepository.CreateAsync(newOwner);
        await ApplyExternalContactBankAsync(createdContact, owner.BankName, owner.RoutingNumber, owner.AccountNumber, owner.BankAccountTypeId, owner.NameOnAccount, currentUser);
        return (true, false, createdContact, null);
    }

    // Any contact type (Company, Owner, Tenant, Vendor): required fields follow the type.
    public async Task<(bool Success, bool Updated, Contact? Contact, string? ErrorMessage)> UpsertExternalContactAsync(ExternalContact externalContact, Guid organizationId, int officeId, Guid currentUser, string fieldLabel)
    {
        var entityType = (EntityType)externalContact.EntityTypeId;
        var (existingContact, lookupError) = await FindExistingExternalContactAsync(externalContact, entityType, organizationId, officeId, fieldLabel);
        if (lookupError != null)
            return (false, false, null, lookupError);

        if (existingContact != null)
        {
            if (entityType == EntityType.Vendor)
                externalContact.ApplyToExistingVendorContact(existingContact, officeId, currentUser);
            else
                externalContact.ApplyToExistingOwnerContact(existingContact, officeId, currentUser);
            if (entityType == EntityType.Company)
                externalContact.ApplyCompanyDefaults(existingContact);
            var updateImageError = await StoreOwnerDocumentsAsync(externalContact, existingContact, organizationId, officeId, fieldLabel);
            if (updateImageError != null)
                return (false, false, null, updateImageError);
            var updatedContact = await _contactRepository.UpdateByIdAsync(existingContact);
            await ApplyExternalContactBankAsync(updatedContact, externalContact.BankName, externalContact.RoutingNumber, externalContact.AccountNumber, externalContact.BankAccountTypeId, externalContact.NameOnAccount, currentUser);
            return (true, true, updatedContact, null);
        }

        var code = await GenerateContactCodeAsync(organizationId, (int)entityType);
        var newContact = entityType switch
        {
            EntityType.Vendor => externalContact.ToNewVendorContactModel(organizationId, officeId, code, currentUser),
            EntityType.Tenant => externalContact.ToNewTenantContactModel(organizationId, officeId, code, currentUser),
            EntityType.Company => externalContact.ToNewCompanyContactModel(organizationId, officeId, code, currentUser),
            _ => externalContact.ToNewOwnerContactModel(organizationId, officeId, code, currentUser)
        };
        if (entityType == EntityType.Company)
            externalContact.ApplyCompanyDefaults(newContact);
        var createImageError = await StoreOwnerDocumentsAsync(externalContact, newContact, organizationId, officeId, fieldLabel);
        if (createImageError != null)
            return (false, false, null, createImageError);
        var createdContact = await _contactRepository.CreateAsync(newContact);
        await ApplyExternalContactBankAsync(createdContact, externalContact.BankName, externalContact.RoutingNumber, externalContact.AccountNumber, externalContact.BankAccountTypeId, externalContact.NameOnAccount, currentUser);
        return (true, false, createdContact, null);
    }

    public async Task<(bool Success, Guid? ContactId, string? ErrorMessage)> UpsertExternalVendorAsync(ExternalContact vendor, Guid organizationId, int officeId, Guid currentUser)
    {
        var (existingContact, lookupError) = await FindExistingExternalContactAsync(vendor, vendor.ResolveEntityType(EntityType.Vendor), organizationId, officeId, "Vendor");
        if (lookupError != null)
            return (false, null, lookupError);

        if (existingContact != null)
        {
            vendor.ApplyToExistingVendorContact(existingContact, officeId, currentUser);
            var updateImageError = await StoreOwnerDocumentsAsync(vendor, existingContact, organizationId, officeId, "Vendor");
            if (updateImageError != null)
                return (false, null, updateImageError);
            var updatedContact = await _contactRepository.UpdateByIdAsync(existingContact);
            await ApplyExternalContactBankAsync(updatedContact, vendor.BankName, vendor.RoutingNumber, vendor.AccountNumber, vendor.BankAccountTypeId, vendor.NameOnAccount, currentUser);
            return (true, updatedContact.ContactId, null);
        }

        var createdType = vendor.ResolveEntityType(EntityType.Vendor);
        var code = await GenerateContactCodeAsync(organizationId, (int)createdType);
        var newVendor = vendor.ToNewVendorContactModel(organizationId, officeId, code, currentUser);
        var createImageError = await StoreOwnerDocumentsAsync(vendor, newVendor, organizationId, officeId, "Vendor");
        if (createImageError != null)
            return (false, null, createImageError);
        var createdContact = await _contactRepository.CreateAsync(newVendor);
        await ApplyExternalContactBankAsync(createdContact, vendor.BankName, vendor.RoutingNumber, vendor.AccountNumber, vendor.BankAccountTypeId, vendor.NameOnAccount, currentUser);
        return (true, createdContact.ContactId, null);
    }

    private async Task<string?> StoreOwnerDocumentsAsync(ExternalContact externalContact, Contact contact, Guid organizationId, int officeId, string fieldLabel)
    {
        if (string.IsNullOrWhiteSpace(externalContact.DocumentFront) && string.IsNullOrWhiteSpace(externalContact.DocumentBack) && string.IsNullOrWhiteSpace(externalContact.W9))
            return null;

        var office = await _organizationRepository.GetOfficeByIdAsync(officeId, organizationId);
        var officeName = office?.Name;
        var frontError = await StoreDocumentUrlAsync(externalContact.DocumentFront, organizationId, officeName, ImageType.OwnerDocuments, allowPdf: false, path => contact.DocumentFront = path);
        if (frontError != null)
            return $"{fieldLabel}.documentFront {frontError}";

        var backError = await StoreDocumentUrlAsync(externalContact.DocumentBack, organizationId, officeName, ImageType.OwnerDocuments, allowPdf: false, path => contact.DocumentBack = path);
        if (backError != null)
            return $"{fieldLabel}.documentBack {backError}";

        var w9Error = await StoreDocumentUrlAsync(externalContact.W9, organizationId, officeName, ImageType.W9Forms, allowPdf: true, path => contact.W9Path = path);
        if (w9Error != null)
            return $"{fieldLabel}.w9 {w9Error}";

        return null;
    }

    private async Task<string?> StoreDocumentUrlAsync(string? url, Guid organizationId, string? officeName, ImageType imageType, bool allowPdf, Action<string> assignPath)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;

        var (storedPath, errorMessage) = await _fileUrlImporter.DownloadAndSaveDocumentAsync(organizationId, officeName, url, imageType, allowPdf);
        if (errorMessage != null || string.IsNullOrWhiteSpace(storedPath))
            return errorMessage ?? "Unable to download file";

        assignPath(storedPath);
        return null;
    }

    /// <summary>
    /// A reservation's contact from the external API: updates the matching contact (by externalRefNo, then email) or creates one
    /// of the given type. No documents are stored for reservation contacts.
    /// </summary>
    public async Task<(bool Success, Guid? ContactId, string? ErrorMessage)> UpsertExternalReservationContactAsync(ExternalContact contact, EntityType entityType, string fieldLabel, Guid organizationId, int officeId, Guid currentUser)
    {
        var (existing, lookupError) = await FindExistingExternalContactAsync(contact, entityType, organizationId, officeId, fieldLabel);
        if (lookupError != null)
            return (false, null, lookupError);

        if (existing != null)
        {
            contact.ApplyToExistingOwnerContact(existing, officeId, currentUser);
            var updated = await _contactRepository.UpdateByIdAsync(existing);
            await ApplyExternalContactBankAsync(updated, contact.BankName, contact.RoutingNumber, contact.AccountNumber, contact.BankAccountTypeId, contact.NameOnAccount, currentUser);
            return (true, updated.ContactId, null);
        }

        var code = await GenerateContactCodeAsync(organizationId, (int)entityType);
        var created = entityType switch
        {
            EntityType.Company => await _contactRepository.CreateAsync(contact.ToNewCompanyContactModel(organizationId, officeId, code, currentUser)),
            EntityType.Owner => await _contactRepository.CreateAsync(contact.ToNewOwnerContactModel(organizationId, officeId, code, currentUser)),
            _ => await _contactRepository.CreateAsync(contact.ToNewTenantContactModel(organizationId, officeId, code, currentUser))
        };
        await ApplyExternalContactBankAsync(created, contact.BankName, contact.RoutingNumber, contact.AccountNumber, contact.BankAccountTypeId, contact.NameOnAccount, currentUser);
        return (true, created.ContactId, null);
    }
    /// <summary>
    /// Adds the property code to each owner contact's property list (once; owners that already list it are left alone).
    /// </summary>
    public async Task LinkPropertyToOwnersAsync(string propertyCode, Guid organizationId, Guid currentUser, IEnumerable<Guid?> ownerIds)
    {
        var code = (propertyCode ?? string.Empty).Trim();
        if (code.Length == 0)
            return;

        foreach (var ownerId in ownerIds.Where(id => id is Guid value && value != Guid.Empty).Select(id => id!.Value).Distinct())
        {
            var contact = await _contactRepository.GetContactByIdsAsync(ownerId, organizationId);
            if (contact == null)
                continue;

            var existingCodes = (contact.Properties ?? [])
                .Select(item => (item ?? string.Empty).Trim())
                .Where(item => item.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (existingCodes.Any(item => item.Equals(code, StringComparison.OrdinalIgnoreCase)))
                continue;

            existingCodes.Add(code);
            contact.Properties = existingCodes;
            contact.ModifiedBy = currentUser;
            await _contactRepository.UpdateByIdAsync(contact);
        }
    }

    /// <summary>
    /// The contact for an owner lead (public owner form): by the owner's email (linking the contact to the lead if it isn't yet),
    /// otherwise by the lead itself (name and address) in the owner's office. Null when there is none yet.
    /// </summary>
    public async Task<Contact?> GetOwnerLeadContactAsync(LeadOwner owner)
    {
        Contact? contact = null;
        var email = (owner.Email ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(email))
        {
            contact = await _contactRepository.GetContactByEmailAsync(email, owner.OrganizationId);
            if (contact != null && (contact.OwnerLeadId == null || contact.OwnerLeadId <= 0))
            {
                contact.OwnerLeadId = owner.OwnerId;
                contact.ModifiedBy = Guid.Empty;
                contact = await _contactRepository.UpdateByIdAsync(contact);
            }
        }
        if (contact == null)
        {
            var officeAccess = owner.OfficeId > 0 ? owner.OfficeId.ToString() : string.Empty;
            if (!string.IsNullOrWhiteSpace(officeAccess))
            {
                contact = await _contactRepository.GetContactByLeadAsync(
                    owner.OrganizationId,
                    officeAccess,
                    owner.OwnerId,
                    owner.FirstName,
                    owner.LastName,
                    owner.Address
                );
            }
        }
        return contact;
    }
    #endregion
}
