using RentAll.Domain.Enums;
using RentAll.Domain.Models;

namespace RentAll.Domain.Helpers;

/// <summary>
/// Field staff (Facilities, Housekeeping and Inspector users with no office role) see only their own tickets:
/// the ones assigned to them, and the ones they opened that nobody has been assigned yet.
/// </summary>
public static class TicketAccess
{
    private static readonly RoleType[] FieldStaffRoles = [RoleType.Facilities, RoleType.Housekeeping, RoleType.Inspector];

    private static readonly RoleType[] AllTicketsRoles = [RoleType.SuperAdmin, RoleType.Admin, RoleType.OfficeAdmin, RoleType.Accounting, RoleType.AccountingAdmin, RoleType.Agent, RoleType.AgentAdmin, RoleType.PropertyManager, RoleType.PropertyManagerAdmin, RoleType.PartnerAdmin, RoleType.RentRollAdmin, RoleType.ITAdmin];

    public static bool SeesOnlyOwnTickets(string? userGroups)
    {
        var groups = (userGroups ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return HasAny(groups, FieldStaffRoles) && !HasAny(groups, AllTicketsRoles);
    }

    public static bool IsOwnTicket(Ticket ticket, Guid userId)
        => ticket.AssigneeId.HasValue ? ticket.AssigneeId.Value == userId : ticket.CreatedBy == userId;

    private static bool HasAny(string[] groups, RoleType[] roles)
        => roles.Any(role => groups.Contains(role.ToString(), StringComparer.OrdinalIgnoreCase));
}
