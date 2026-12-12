namespace RentAll.Domain.Managers;

public partial class ContactManager
{
    #region Property Codes
    /// <summary>
    /// Adds a property code to each requested contact the user can see (by office access), skipping contacts that already
    /// have it (codes are trimmed and compared ignoring case). Returns how many distinct contacts were asked for and how many were updated.
    /// </summary>
    public async Task<(int RequestedCount, int UpdatedCount)> AppendPropertyCodeToContactsAsync(Guid organizationId, string officeAccess, IEnumerable<Guid> contactIds, string propertyCode, Guid currentUser)
    {
        var normalizedPropertyCode = propertyCode.Trim();
        var requestedContactIds = contactIds.Where(contactId => contactId != Guid.Empty).Distinct().ToHashSet();
        if (requestedContactIds.Count == 0)
            return (0, 0);

        var accessibleContacts = (await _contactRepository.GetContactsByOfficeIdAsync(organizationId, officeAccess)).Where(contact => requestedContactIds.Contains(contact.ContactId)).ToList();
        var updatedCount = 0;

        foreach (var contact in accessibleContacts)
        {
            var existingCodes = (contact.Properties ?? []).Select(code => (code ?? string.Empty).Trim()).Where(code => code.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (existingCodes.Any(code => code.Equals(normalizedPropertyCode, StringComparison.OrdinalIgnoreCase)))
                continue;

            existingCodes.Add(normalizedPropertyCode);
            contact.Properties = existingCodes;
            contact.ModifiedBy = currentUser;

            await _contactRepository.UpdateByIdAsync(contact);
            updatedCount++;
        }

        return (requestedContactIds.Count, updatedCount);
    }
    #endregion
}
