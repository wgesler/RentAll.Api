using RentAll.Domain.Models;
using RentAll.Domain.Models.Properties;

namespace RentAll.Domain.Interfaces.Managers;

public interface IPropertyManager
{
    Task UpdatePropertyOfficeAsync(Property property, Guid currentUser);
    Task<(PropertyListingShare Share, string Token)> CreateListingShareLinkAsync(Guid propertyId, Guid organizationId);
}
