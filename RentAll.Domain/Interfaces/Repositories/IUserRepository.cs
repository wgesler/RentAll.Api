using RentAll.Domain.Enums;
using RentAll.Domain.Models;

namespace RentAll.Domain.Interfaces.Repositories
{
    public interface IUserRepository
    {
        #region Users
        Task<IEnumerable<User>> GetUsersByOrganizationIdAsync(Guid organizationId);
        Task<IEnumerable<User>> GetUsersByRoleTypeAsync(Guid organizationId, string roleType);
        Task<User?> GetUserByIdAsync(Guid userId);
        Task<User?> GetUserByIdsAsync(Guid userId, Guid organizationId);
        Task<User?> GetUserByEmailAsync(string email);
        Task<bool> ExistsByEmailAsync(string email);

        Task<User> CreateAsync(User user);
        Task<User> AddDefaultAdminAsync(Guid organizationId, int officeId, string phone, RoleType userGroup, string passwordHash, Guid createdBy);
        Task<User> UpdateByIdAsync(User user);
        Task UpdateAuthActivityByIdAsync(Guid userId, DateTimeOffset? lastLoginOn = null, DateTimeOffset? lastSeenOn = null, DateTimeOffset? lastLogoutOn = null);
        Task DeleteUserByIdAsync(Guid userId);
        #endregion

        #region Refresh Tokens
        Task<RefreshToken?> GetRefreshTokenByTokenHashAsync(string tokenHash);
        Task<RefreshToken?> GetRefreshTokenByIdAsync(Guid refreshTokenId);
        Task<IEnumerable<RefreshToken>> GetRefreshTokensByUserIdAsync(Guid userId);
        Task<IEnumerable<RefreshToken>> GetActiveRefreshTokensByUserIdAsync(Guid userId);

        Task<RefreshToken> CreateRefreshTokenAsync(RefreshToken refreshToken);
        Task DeleteRefreshTokenByIdAsync(Guid refreshTokenId);
        Task DeleteExpiredRefreshTokensAsync();
        #endregion

        #region Password Reset Tokens
        Task<PasswordResetToken?> GetPasswordResetTokenByTokenHashAsync(string tokenHash);
        Task<PasswordResetToken> CreatePasswordResetTokenAsync(PasswordResetToken passwordResetToken);
        Task<bool> MarkPasswordResetTokenUsedAsync(Guid passwordResetTokenId);
        #endregion
    }
}
