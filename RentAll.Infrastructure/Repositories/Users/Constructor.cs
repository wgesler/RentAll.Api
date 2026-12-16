using Microsoft.Extensions.Options;
using RentAll.Domain.Configuration;
using RentAll.Domain.Enums;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Models;
using System.Text.Json;

namespace RentAll.Infrastructure.Repositories.Users
{
    public partial class UserRepository : IUserRepository
    {
        private readonly string _dbConnectionString;

        public UserRepository(IOptions<AppSettings> appSettings)
        {
            _dbConnectionString = appSettings.Value.DbConnections.Find(o => o.DbName.Equals("rentall", StringComparison.CurrentCultureIgnoreCase))!.ConnectionString;
        }

        private User ConvertEntityToModel(UserEntity e)
        {
            List<string> userGroups = new List<string>();
            if (!string.IsNullOrWhiteSpace(e.UserGroups))
            {
                try
                {
                    userGroups = JsonSerializer.Deserialize<List<string>>(e.UserGroups) ?? new List<string>();
                }
                catch
                {
                    userGroups = new List<string>();
                }
            }

            List<int> officeAccess = new List<int>();
            if (!string.IsNullOrWhiteSpace(e.OfficeAccess))
            {
                try
                {
                    officeAccess = JsonSerializer.Deserialize<List<int>>(e.OfficeAccess) ?? new List<int>();
                }
                catch
                {
                    officeAccess = new List<int>();
                }
            }

            List<string> properties = new List<string>();
            if (!string.IsNullOrWhiteSpace(e.Properties))
            {
                try
                {
                    properties = JsonSerializer.Deserialize<List<string>>(e.Properties) ?? new List<string>();
                }
                catch
                {
                    properties = new List<string>();
                }
            }

            var response = new User()
            {
                UserId = e.UserId,
                OrganizationId = e.OrganizationId,
                OrganizationName = e.OrganizationName,
                AgentId = e.AgentId,
                ContactId = e.ContactId,
                CommissionRate = e.CommissionRate,
                DocuSignUserId = e.DocuSignUserId,
                LastLoginOn = e.LastLoginOn,
                LastSeenOn = e.LastSeenOn,
                LastLogoutOn = e.LastLogoutOn,
                IsLoggedIn = e.IsLoggedIn,
                Username = e.Email,
                FirstName = e.FirstName,
                LastName = e.LastName,
                Email = e.Email,
                Phone = e.Phone,
                PasswordHash = e.PasswordHash,
                IsActive = e.IsActive,
                AbleToChangeRoles = e.AbleToChangeRoles,
                UserGroups = userGroups,
                OfficeAccess = officeAccess,
                Properties = properties,
                ProfilePath = e.ProfilePath,
                StartupPage = (StartupPage)e.StartupPageId,
                DefaultPageSize = e.DefaultPageSize,
                DefaultOfficeId = e.DefaultOfficeId,
                CreatedOn = e.CreatedOn,
                CreatedBy = e.CreatedBy,
                ModifiedOn = e.ModifiedOn,
                ModifiedBy = e.ModifiedBy
            };

            return response;
        }

        private RefreshToken ConvertEntityToModel(RefreshTokenEntity e)
        {
            var response = new RefreshToken()
            {
                RefreshTokenId = e.RefreshTokenId,
                UserId = e.UserId,
                TokenHash = e.TokenHash,
                ExpiresOn = e.ExpiresOn,
                CreatedOn = e.CreatedOn
            };

            return response;
        }
    }

}
