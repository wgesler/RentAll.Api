using RentAll.Domain.Models.Common;

namespace RentAll.Api.Dtos.Users;

public class UserResponseDto
{
    public Guid UserId { get; set; }
    public Guid OrganizationId { get; set; }
    public string? OrganizationName { get; set; }
    public Guid? AgentId { get; set; }
    public Guid? ContactId { get; set; }
    public decimal CommissionRate { get; set; }
    public Guid? DocuSignUserId { get; set; }
    public DateTimeOffset? LastLoginOn { get; set; }
    public DateTimeOffset? LastSeenOn { get; set; }
    public DateTimeOffset? LastLogoutOn { get; set; }
    public bool IsLoggedIn { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public List<string> UserGroups { get; set; } = new List<string>();
    public List<int> OfficeAccess { get; set; } = new List<int>();
    public List<string> Properties { get; set; } = new List<string>();
    public string? ProfilePath { get; set; }
    public FileDetails? FileDetails { get; set; }
    public int StartupPageId { get; set; }
    public int DefaultPageSize { get; set; }
    public int? DefaultOfficeId { get; set; }
    public bool IsActive { get; set; }
    public bool AbleToChangeRoles { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset ModifiedOn { get; set; }
    public Guid ModifiedBy { get; set; }

    public UserResponseDto(User user)
    {
        UserId = user.UserId;
        OrganizationId = user.OrganizationId;
        OrganizationName = user.OrganizationName;
        AgentId = user.AgentId;
        ContactId = user.ContactId;
        CommissionRate = user.CommissionRate;
        DocuSignUserId = user.DocuSignUserId;
        LastLoginOn = user.LastLoginOn;
        LastSeenOn = user.LastSeenOn;
        LastLogoutOn = user.LastLogoutOn;
        IsLoggedIn = user.IsLoggedIn;
        FirstName = user.FirstName;
        LastName = user.LastName;
        Email = user.Email;
        Phone = user.Phone;
        UserGroups = user.UserGroups;
        OfficeAccess = user.OfficeAccess;
        Properties = user.Properties;
        ProfilePath = user.ProfilePath;
        FileDetails = user.FileDetails;
        StartupPageId = (int)user.StartupPage;
        DefaultPageSize = user.DefaultPageSize;
        DefaultOfficeId = user.DefaultOfficeId;
        IsActive = user.IsActive;
        AbleToChangeRoles = user.AbleToChangeRoles;
        CreatedOn = user.CreatedOn;
        CreatedBy = user.CreatedBy;
        ModifiedOn = user.ModifiedOn;
        ModifiedBy = user.ModifiedBy;
    }
}
