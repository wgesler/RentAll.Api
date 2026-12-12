using RentAll.Domain.Helpers;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Properties;

namespace RentAll.Domain.Managers;

public class PropertyManager : IPropertyManager
{
    private readonly IPropertyRepository _propertyRepository;
    private readonly IContactRepository _contactRepository;

    public PropertyManager(
        IPropertyRepository propertyRepository,
        IContactRepository contactRepository)
    {
        _propertyRepository = propertyRepository;
        _contactRepository = contactRepository;
    }

    public async Task UpdatePropertyOfficeAsync(Property p, Guid currentUser)
    {
        if (p.Owner1Id is { } owner1Id && owner1Id != Guid.Empty)
        {
            var contact = await _contactRepository.GetContactByIdsAsync(owner1Id, p.OrganizationId);
            if (contact == null)
                return;

            contact.OfficeId = p.OfficeId;
            contact.ModifiedBy = currentUser;
            _ = await _contactRepository.UpdateByIdAsync(contact);
        }

        if (p.Owner2Id is { } owner2Id && owner2Id != Guid.Empty)
        {
            var contact = await _contactRepository.GetContactByIdsAsync(owner2Id, p.OrganizationId);
            if (contact == null)
                return;

            contact.OfficeId = p.OfficeId;
            contact.ModifiedBy = currentUser;
            _ = await _contactRepository.UpdateByIdAsync(contact);
        }

        if (p.Owner3Id != null && p.Owner3Id != Guid.Empty)
        {
            var contact = await _contactRepository.GetContactByIdsAsync(p.Owner3Id.Value, p.OrganizationId);
            if (contact == null)
                return;

            contact.OfficeId = p.OfficeId;
            contact.ModifiedBy = currentUser;
            _ = await _contactRepository.UpdateByIdAsync(contact);
        }
    }

    #region Listing Share
    /// <summary>
    /// Creates (or replaces) the property's listing share link. Good for 30 days. Only the token hash is stored; the token is returned once.
    /// Used by both the property page and the partner page.
    /// </summary>
    public async Task<(PropertyListingShare Share, string Token)> CreateListingShareLinkAsync(Guid propertyId, Guid organizationId)
    {
        var token = ShareToken.Generate();
        var tokenHash = ShareToken.ComputeSha256Hex(token);

        var share = new PropertyListingShare
        {
            ShareId = Guid.NewGuid(),
            PropertyId = propertyId,
            OrganizationId = organizationId,
            TokenHash = tokenHash,
            ExpiresOn = DateTimeOffset.UtcNow.AddDays(30)
        };

        var created = await _propertyRepository.UpsertPropertyListingShareByPropertyIdAsync(share);
        return (created, token);
    }
    #endregion
}
