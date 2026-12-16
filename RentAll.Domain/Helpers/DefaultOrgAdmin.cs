using RentAll.Domain.Models;

namespace RentAll.Domain.Helpers;

/// <summary>
/// The organization's default admin user: the one whose email starts with "admin@" (set up with the organization).
/// Only a SuperAdmin (or that user, for their own profile) may edit it, and only a SuperAdmin may delete it.
/// </summary>
public static class DefaultOrgAdmin
{
    public static bool IsDefaultOrgAdmin(User user) => !string.IsNullOrWhiteSpace(user.Email) && user.Email.StartsWith("admin@", StringComparison.OrdinalIgnoreCase);

    /// <summary>Users who may always change their own roles and offices: the default admin, and anyone a SuperAdmin marked AbleToChangeRoles.</summary>
    public static bool CanChangeOwnAccess(User user) => IsDefaultOrgAdmin(user) || user.AbleToChangeRoles;
}
