using RentAll.Domain.Enums;
using RentAll.Domain.Models;
using RentAll.Domain.Models.Leads;
using RentAll.Domain.Models.Properties;

namespace RentAll.Domain.Interfaces.Managers;

public interface IPropertyManager
{
    Task UpdatePropertyOfficeAsync(Property property, Guid currentUser);
    Task<(PropertyListingShare Share, string Token)> CreateListingShareLinkAsync(Guid propertyId, Guid organizationId);
    Task<Property> UpdatePropertyAsync(Property property, Property existingProperty, Guid currentUser);
    Task<decimal?> GetDefaultMonthlyUtilityAllowanceAsync(Guid organizationId, int officeId, PropertyType propertyType, int bedrooms);
    Task<string?> SaveExternalPropertyAgreementAsync(Property property, ExternalPropertyAgreementValues values);
    Task<(PropertyPhotoImportQueued? PhotoImport, string? ErrorMessage, string? Detail)> SyncExternalPhotosAsync(ExternalPhotoKeys keys, Property property, IReadOnlyList<ExternalPhoto> desiredPhotos);
    Task<bool> ProcessNextPhotoImportAsync(CancellationToken cancellationToken);
    Task<Property?> FindOwnerFormPropertyAsync(string propertyCode, Guid organizationId, int officeId);
    Task<Property> CreateOwnerFormPropertyAsync(LeadOwner owner, Property property);
    Task<Property> UpdateOwnerFormPropertyAsync(LeadOwner owner, Property property, Property existingProperty);
    Task ProtectAgreementAccountNumberAsync(PropertyAgreement agreement);
    Task<string> RevealAgreementAccountNumberAsync(PropertyAgreement agreement);
}
