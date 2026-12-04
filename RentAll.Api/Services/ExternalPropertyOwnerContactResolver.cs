using RentAll.Api.Dtos.Contacts.ContactCards;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using System.Text.Json;

namespace RentAll.Api.Services;

public class ExternalPropertyOwnerContactResolver
{
    private readonly IContactRepository _contactRepository;
    private readonly IContactManager _contactManager;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly ExternalPropertyPhotoUrlImporter _urlImporter;
    private readonly ContactCardStore _contactCardStore;
    private readonly ContactBankStore _contactBankStore;

    public ExternalPropertyOwnerContactResolver(
        IContactRepository contactRepository,
        IContactManager contactManager,
        IOrganizationRepository organizationRepository,
        ExternalPropertyPhotoUrlImporter urlImporter,
        ContactCardStore contactCardStore,
        ContactBankStore contactBankStore)
    {
        _contactRepository = contactRepository;
        _contactManager = contactManager;
        _organizationRepository = organizationRepository;
        _urlImporter = urlImporter;
        _contactCardStore = contactCardStore;
        _contactBankStore = contactBankStore;
    }

    public async Task<(bool Success, Guid? Owner1Id, Guid? Owner2Id, Guid? Owner3Id, Guid? PropertyVendorContactId, string? ErrorMessage)> ResolveContactsAsync(CreateExternalPropertyDto dto, ExternalPropertyIntakeContext context, Guid currentUser)
    {
        var leaseType = (PropertyLeaseType)dto.PropertyLeaseTypeId;
        Guid? owner1Id = null;
        Guid? owner2Id = null;
        Guid? owner3Id = null;
        Guid? propertyVendorContactId = null;

        if (leaseType is PropertyLeaseType.Direct or PropertyLeaseType.ThirdParty)
        {
            var vendorResult = await ResolveVendorAsync(dto.Vendor!, context.OrganizationId, context.OfficeId, currentUser);
            if (!vendorResult.Success)
                return (false, null, null, null, null, vendorResult.ErrorMessage);
            propertyVendorContactId = vendorResult.ContactId;
        }

        if (dto.Owner1 != null)
        {
            var owner1Result = await ResolveOwnerAsync(dto.Owner1, context.OrganizationId, context.OfficeId, currentUser, "Owner1");
            if (!owner1Result.Success)
                return (false, null, null, null, null, owner1Result.ErrorMessage);
            owner1Id = owner1Result.Contact?.ContactId;
        }

        if (dto.Owner2 != null)
        {
            var owner2Result = await ResolveOwnerAsync(dto.Owner2, context.OrganizationId, context.OfficeId, currentUser, "Owner2");
            if (!owner2Result.Success)
                return (false, null, null, null, null, owner2Result.ErrorMessage);
            owner2Id = owner2Result.Contact?.ContactId;
        }

        if (dto.Owner3 != null)
        {
            var owner3Result = await ResolveOwnerAsync(dto.Owner3, context.OrganizationId, context.OfficeId, currentUser, "Owner3");
            if (!owner3Result.Success)
                return (false, null, null, null, null, owner3Result.ErrorMessage);
            owner3Id = owner3Result.Contact?.ContactId;
        }

        return (true, owner1Id, owner2Id, owner3Id, propertyVendorContactId, null);
    }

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

    public async Task<(bool Success, string? ErrorMessage)> TryApplyContactPatchesAsync(JsonElement body, ExternalPropertyIntakeContext context, UpdatePropertyDto updateDto, Guid currentUser)
    {
        if (TryGetContact(body, "owner1", out var owner1))
        {
            var owner1Result = await ResolveOwnerAsync(owner1, context.OrganizationId, context.OfficeId, currentUser, "Owner1");
            if (!owner1Result.Success)
                return (false, owner1Result.ErrorMessage);
            updateDto.Owner1Id = owner1Result.Contact?.ContactId;
        }

        if (TryGetContact(body, "owner2", out var owner2))
        {
            var owner2Result = await ResolveOwnerAsync(owner2, context.OrganizationId, context.OfficeId, currentUser, "Owner2");
            if (!owner2Result.Success)
                return (false, owner2Result.ErrorMessage);
            updateDto.Owner2Id = owner2Result.Contact?.ContactId;
        }

        if (TryGetContact(body, "owner3", out var owner3))
        {
            var owner3Result = await ResolveOwnerAsync(owner3, context.OrganizationId, context.OfficeId, currentUser, "Owner3");
            if (!owner3Result.Success)
                return (false, owner3Result.ErrorMessage);
            updateDto.Owner3Id = owner3Result.Contact?.ContactId;
        }

        if (TryGetContact(body, "vendor", out var vendor))
        {
            var vendorResult = await ResolveVendorAsync(vendor, context.OrganizationId, context.OfficeId, currentUser);
            if (!vendorResult.Success)
                return (false, vendorResult.ErrorMessage);
            updateDto.VendorId = vendorResult.ContactId;
        }

        return (true, null);
    }

    public static bool TryGetContact(JsonElement body, string fieldName, out ExternalPropertyContactDto contact)
    {
        contact = new ExternalPropertyContactDto();
        if (body.ValueKind != JsonValueKind.Object)
            return false;

        if (!TryGetProperty(body, fieldName, out var contactElement) || contactElement.ValueKind != JsonValueKind.Object)
            return false;

        return TryMapContactElement(contactElement, out contact);
    }

    public static bool TryMapContactElement(JsonElement contactElement, out ExternalPropertyContactDto contact)
    {
        contact = new ExternalPropertyContactDto();
        if (contactElement.ValueKind != JsonValueKind.Object)
            return false;

        contact.FirstName = TryGetTrimmedString(contactElement, "firstName") ?? string.Empty;
        contact.LastName = TryGetTrimmedString(contactElement, "lastName") ?? string.Empty;
        contact.Email = TryGetTrimmedString(contactElement, "email") ?? string.Empty;
        contact.Phone = TryGetTrimmedString(contactElement, "phone");
        contact.Address1 = TryGetTrimmedString(contactElement, "address1");
        contact.Address2 = TryGetTrimmedString(contactElement, "address2");
        contact.City = TryGetTrimmedString(contactElement, "city");
        contact.State = TryGetTrimmedString(contactElement, "state");
        contact.Zip = TryGetTrimmedString(contactElement, "zip");
        contact.CompanyName = TryGetTrimmedString(contactElement, "companyName");
        contact.BankName = TryGetTrimmedString(contactElement, "bankName");
        contact.RoutingNumber = TryGetTrimmedString(contactElement, "routingNumber");
        contact.AccountNumber = TryGetTrimmedString(contactElement, "accountNumber");
        contact.NameOnAccount = TryGetTrimmedString(contactElement, "nameOnAccount");
        if (TryGetProperty(contactElement, "bankAccountTypeId", out var bankAccountTypeElement) && TryCoerceInt32(bankAccountTypeElement, out var bankAccountTypeId))
            contact.BankAccountTypeId = bankAccountTypeId;
        if (TryGetProperty(contactElement, "entityTypeId", out var entityTypeElement)
            && ExternalPropertyContactDto.TryCoerceContactEntityType(entityTypeElement, out var entityTypeId))
            contact.EntityTypeId = entityTypeId;
        if (TryGetProperty(contactElement, "ownerTypeId", out var ownerTypeElement) && TryCoerceInt32(ownerTypeElement, out var ownerTypeId))
            contact.OwnerTypeId = ownerTypeId;
        if (TryGetProperty(contactElement, "vendorTypeId", out var vendorTypeElement) && TryCoerceInt32(vendorTypeElement, out var vendorTypeId))
            contact.VendorTypeId = vendorTypeId;
        contact.CardName = TryGetTrimmedString(contactElement, "cardName");
        contact.CardNumber = TryGetTrimmedString(contactElement, "cardNumber");
        if (TryGetProperty(contactElement, "cardTypeId", out var cardTypeElement)
            && ExternalPropertyContactDto.TryCoerceCardType(cardTypeElement, out var cardTypeId))
            contact.CardTypeId = cardTypeId;

        contact.ContactCard = TryGetContactCard(contactElement) ?? contact.GetResolvedContactCard();

        return true;
    }

    private async Task ApplyContactCardAsync(Contact contact, UpsertContactCardDto? card, Guid currentUser)
    {
        if (card == null || card.IsEmpty())
            return;

        int? cardId;
        if (contact.ContactCardId is > 0)
        {
            var existing = await _contactRepository.GetContactCardByIdAsync(contact.ContactCardId.Value, contact.OrganizationId, contact.OfficeId);
            if (existing == null)
                cardId = await CreateContactCardAsync(contact.OrganizationId, contact.OfficeId, card);
            else
            {
                var updateDto = new UpdateContactCardDto
                {
                    ContactCardId = existing.ContactCardId,
                    CardTypeId = card.CardTypeId,
                    CardName = card.CardName,
                    CardNumber = card.CardNumber
                };
                var model = updateDto.ToModel(contact.OrganizationId, contact.OfficeId);
                var updated = await _contactCardStore.UpdateAsync(model, card.CardNumber, existing);
                cardId = updated.ContactCardId;
            }
        }
        else
        {
            cardId = await CreateContactCardAsync(contact.OrganizationId, contact.OfficeId, card);
        }

        if (contact.ContactCardId != cardId)
        {
            contact.ContactCardId = cardId;
            contact.ModifiedBy = currentUser;
            await _contactRepository.UpdateByIdAsync(contact);
        }
        await _contactCardStore.SyncDefaultCardAsync(contact);
    }

    private async Task<int> CreateContactCardAsync(Guid organizationId, int officeId, UpsertContactCardDto card)
    {
        var createDto = new CreateContactCardDto { CardTypeId = card.CardTypeId, CardName = card.CardName, CardNumber = card.CardNumber };
        var model = createDto.ToModel(organizationId, officeId);
        var created = await _contactCardStore.CreateAsync(model, model.CardNumber);
        return created.ContactCardId;
    }

    private static UpsertContactCardDto? TryGetContactCard(JsonElement contactElement)
    {
        if (!TryGetProperty(contactElement, "contactCard", out var cardElement) || cardElement.ValueKind != JsonValueKind.Object)
            return null;

        var card = new UpsertContactCardDto
        {
            CardName = TryGetTrimmedString(cardElement, "cardName") ?? string.Empty,
            CardNumber = TryGetTrimmedString(cardElement, "cardNumber") ?? string.Empty
        };

        if (TryGetProperty(cardElement, "cardTypeId", out var typeElement)
            && ExternalPropertyContactDto.TryCoerceCardType(typeElement, out var nestedCardTypeId))
            card.CardTypeId = nestedCardTypeId;

        return card.IsEmpty() ? null : card;
    }

    public static (bool Success, ExternalPropertyIntakeContext? Context, string? ErrorMessage) TryParseIntakeContext(JsonElement body)
        => ExternalPropertyIntakeJson.TryParseIntakeContext(body);

    public static (bool Success, ExternalPropertyKeyDto? Keys, string? ErrorMessage) TryParsePropertyKeys(JsonElement propertyBody, ExternalPropertyIntakeContext context)
    {
        if (propertyBody.ValueKind != JsonValueKind.Object)
            return (false, null, "Property data is required");

        if (!TryGetProperty(propertyBody, "propertyCode", out var propertyCodeElement) || propertyCodeElement.ValueKind != JsonValueKind.String)
            return (false, null, "PropertyCode is required");

        var propertyCode = propertyCodeElement.GetString()?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(propertyCode))
            return (false, null, "PropertyCode is required");

        return (true, new ExternalPropertyKeyDto
        {
            OrganizationId = context.OrganizationId,
            OfficeId = context.OfficeId,
            VendorId = context.PartnerVendorId,
            PropertyCode = propertyCode
        }, null);
    }

    public Task<(bool Success, bool Updated, Contact? Contact, string? ErrorMessage)> UpsertOwnerAsync(
        ExternalPropertyContactDto owner,
        Guid organizationId,
        int officeId,
        Guid currentUser,
        string fieldLabel = "Owner")
        => ResolveOwnerAsync(owner, organizationId, officeId, currentUser, fieldLabel);

    /// <summary>
    /// The one lookup for every external contact (reservation contacts, contacts batch, property owners and vendor).
    /// The office may require an ExternalRefNo. Then ExternalRefNo and contact type, then email and contact type: a
    /// person can be an owner and a tenant, as two contacts. A null contact with no error means create a new one.
    /// </summary>
    public async Task<(Contact? Contact, string? ErrorMessage)> FindExistingExternalContactAsync(ExternalPropertyContactDto contactDto, EntityType entityType, Guid organizationId, int officeId, string fieldLabel)
    {
        var externalRefNo = contactDto.ExternalRefNo?.Trim();
        if (string.IsNullOrWhiteSpace(externalRefNo))
        {
            var office = await _organizationRepository.GetOfficeByIdAsync(officeId, organizationId);
            if (office?.UseExternalRefNo == true)
                return (null, $"{fieldLabel}.externalRefNo is required for this office.");
        }
        else
        {
            var byExternalRefNo = (await _contactRepository.GetContactsByExternalRefNoAsync(organizationId, externalRefNo)).Where(contact => contact.EntityType == entityType).ToList();
            if (byExternalRefNo.Count > 1)
                return (null, $"{fieldLabel}.externalRefNo '{externalRefNo}' matches more than one {entityType} contact.");
            if (byExternalRefNo.Count == 1)
                return (byExternalRefNo[0], null);
        }

        var email = contactDto.Email?.Trim();
        if (string.IsNullOrWhiteSpace(email))
            return (null, null);

        var byEmail = await _contactRepository.GetContactsByEmailAndEntityTypeAsync(organizationId, email, (int)entityType);
        if (byEmail.Count > 1)
            return (null, $"{fieldLabel} email '{email}' matches more than one {entityType} contact.");
        if (byEmail.Count == 0)
            return (null, null);

        // Two external records sharing an email are not merged: the matched contact keeps its own ExternalRefNo.
        var matched = byEmail[0];
        var matchedExternalRefNo = matched.ExternalRefNo?.Trim();
        if (!string.IsNullOrWhiteSpace(externalRefNo) && !string.IsNullOrWhiteSpace(matchedExternalRefNo) && !string.Equals(matchedExternalRefNo, externalRefNo, StringComparison.OrdinalIgnoreCase))
            return (null, $"{fieldLabel} email '{email}' belongs to {entityType} contact {matched.ContactCode} with a different externalRefNo '{matchedExternalRefNo}'.");
        return (matched, null);
    }

    private async Task<(bool Success, bool Updated, Contact? Contact, string? ErrorMessage)> ResolveOwnerAsync(ExternalPropertyContactDto owner, Guid organizationId, int officeId, Guid currentUser, string fieldLabel)
    {
        var (isValid, validationError) = owner.IsValid(fieldLabel);
        if (!isValid)
            return (false, false, null, validationError);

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
            await ApplyContactCardAsync(updatedContact, owner.GetResolvedContactCard(), currentUser);
            await ApplyContactBankAsync(updatedContact, owner, currentUser);
            return (true, true, updatedContact, null);
        }

        var createdType = owner.ResolveEntityType(EntityType.Owner);
        var code = await _contactManager.GenerateContactCodeAsync(organizationId, (int)createdType);
        var newOwner = owner.ToNewOwnerContactModel(organizationId, officeId, code, currentUser);
        var createImageError = await StoreOwnerDocumentsAsync(owner, newOwner, organizationId, officeId, fieldLabel);
        if (createImageError != null)
            return (false, false, null, createImageError);
        var createdContact = await _contactRepository.CreateAsync(newOwner);
        await ApplyContactCardAsync(createdContact, owner.GetResolvedContactCard(), currentUser);
        await ApplyContactBankAsync(createdContact, owner, currentUser);
        return (true, false, createdContact, null);
    }

    private async Task<(bool Success, Guid? ContactId, string? ErrorMessage)> ResolveVendorAsync(ExternalPropertyContactDto vendor, Guid organizationId, int officeId, Guid currentUser)
    {
        var (isValid, validationError) = vendor.IsValid("Vendor");
        if (!isValid)
            return (false, null, validationError);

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
            await ApplyContactCardAsync(updatedContact, vendor.GetResolvedContactCard(), currentUser);
            await ApplyContactBankAsync(updatedContact, vendor, currentUser);
            return (true, updatedContact.ContactId, null);
        }

        var createdType = vendor.ResolveEntityType(EntityType.Vendor);
        var code = await _contactManager.GenerateContactCodeAsync(organizationId, (int)createdType);
        var newVendor = vendor.ToNewVendorContactModel(organizationId, officeId, code, currentUser);
        var createImageError = await StoreOwnerDocumentsAsync(vendor, newVendor, organizationId, officeId, "Vendor");
        if (createImageError != null)
            return (false, null, createImageError);
        var createdContact = await _contactRepository.CreateAsync(newVendor);
        await ApplyContactCardAsync(createdContact, vendor.GetResolvedContactCard(), currentUser);
        await ApplyContactBankAsync(createdContact, vendor, currentUser);
        return (true, createdContact.ContactId, null);
    }

    private async Task<string?> StoreOwnerDocumentsAsync(ExternalPropertyContactDto contactDto, Contact contact, Guid organizationId, int officeId, string fieldLabel)
    {
        if (string.IsNullOrWhiteSpace(contactDto.DocumentFront) && string.IsNullOrWhiteSpace(contactDto.DocumentBack) && string.IsNullOrWhiteSpace(contactDto.W9))
            return null;

        var office = await _organizationRepository.GetOfficeByIdAsync(officeId, organizationId);
        var officeName = office?.Name;
        var frontError = await StoreDocumentUrlAsync(contactDto.DocumentFront, organizationId, officeName, ImageType.OwnerDocuments, allowPdf: false, path => contact.DocumentFront = path);
        if (frontError != null)
            return $"{fieldLabel}.documentFront {frontError}";

        var backError = await StoreDocumentUrlAsync(contactDto.DocumentBack, organizationId, officeName, ImageType.OwnerDocuments, allowPdf: false, path => contact.DocumentBack = path);
        if (backError != null)
            return $"{fieldLabel}.documentBack {backError}";

        var w9Error = await StoreDocumentUrlAsync(contactDto.W9, organizationId, officeName, ImageType.W9Forms, allowPdf: true, path => contact.W9Path = path);
        if (w9Error != null)
            return $"{fieldLabel}.w9 {w9Error}";

        return null;
    }

    private async Task<string?> StoreDocumentUrlAsync(string? url, Guid organizationId, string? officeName, ImageType imageType, bool allowPdf, Action<string> assignPath)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;

        var (storedPath, errorMessage) = await _urlImporter.DownloadAndSaveDocumentAsync(organizationId, officeName, url, imageType, allowPdf);
        if (errorMessage != null || string.IsNullOrWhiteSpace(storedPath))
            return errorMessage ?? "Unable to download file";

        assignPath(storedPath);
        return null;
    }

    private Task ApplyContactBankAsync(Contact contact, ExternalPropertyContactDto contactDto, Guid currentUser)
    {
        return _contactBankStore.ApplyExternalAsync(contact, contactDto.BankName, contactDto.RoutingNumber, contactDto.AccountNumber, contactDto.BankAccountTypeId, contactDto.NameOnAccount, currentUser);
    }

    private static bool TryGetProperty(JsonElement body, string name, out JsonElement value)
    {
        foreach (var property in body.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static string? TryGetTrimmedString(JsonElement body, string name)
    {
        if (!TryGetProperty(body, name, out var element) || element.ValueKind != JsonValueKind.String)
            return null;

        var value = element.GetString()?.Trim();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static bool TryCoerceInt32(JsonElement element, out int value)
    {
        value = 0;
        if (element.ValueKind == JsonValueKind.Number)
            return element.TryGetInt32(out value);

        return element.ValueKind == JsonValueKind.String && int.TryParse(element.GetString()?.Trim(), out value);
    }
}
