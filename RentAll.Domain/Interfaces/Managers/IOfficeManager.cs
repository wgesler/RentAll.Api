using RentAll.Domain.Models;
using RentAll.Domain.Models.Common;

namespace RentAll.Domain.Interfaces.Managers;

public interface IOfficeManager
{
    Task CreateMainOfficeForNewOrganizationAsync(Organization organization, FileDetails? fileDetails, string adminPassword, Guid currentUser);
    Task SyncPublicOfficeLogoAsync(Guid organizationId, string? officeName, string? logoPath, FileDetails? uploadedFile);
}
