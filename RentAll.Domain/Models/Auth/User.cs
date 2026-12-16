using RentAll.Domain.Enums;
using RentAll.Domain.Models.Common;

namespace RentAll.Domain.Models;

public class User
{
    public Guid UserId { get; set; }
    public Guid OrganizationId { get; set; }
    public string? OrganizationName { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public Guid? AgentId { get; set; }
    public Guid? ContactId { get; set; }
    public decimal CommissionRate { get; set; }
    public Guid? DocuSignUserId { get; set; }
    public DateTimeOffset? LastLoginOn { get; set; }
    public DateTimeOffset? LastSeenOn { get; set; }
    public DateTimeOffset? LastLogoutOn { get; set; }
    public bool IsLoggedIn { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public List<string> UserGroups { get; set; } = new List<string>();
    public List<int> OfficeAccess { get; set; } = new List<int>();
    public List<string> Properties { get; set; } = new List<string>();
    public string? ProfilePath { get; set; }
    public FileDetails? FileDetails { get; set; }
    public StartupPage StartupPage { get; set; }
    public int DefaultPageSize { get; set; }
    public int? DefaultOfficeId { get; set; }
    public bool IsActive { get; set; }
    public bool AbleToChangeRoles { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset ModifiedOn { get; set; }
    public Guid ModifiedBy { get; set; }
}
