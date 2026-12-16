using RentAll.Domain.Models;

namespace RentAll.Domain.Interfaces.Managers;

public interface IAuthManager
{
    Task<(bool Success, User? User, string? AccessToken, string? RefreshToken, string? ErrorMessage)> LoginAsync(string email, string password);
    Task<(bool Success, User? User, string? AccessToken, string? RefreshToken, string? ErrorMessage)> RegisterAsync(Guid organizationId, string firstName, string lastName, string email, string password);
    Task<(bool Success, User? User, string? AccessToken, string? RefreshToken, string? ErrorMessage)> RefreshTokenAsync(string refreshToken);
    Task<bool> LogoutAsync(string refreshToken);
    Task<(bool Success, string? ErrorMessage)> UpdatePasswordAsync(Guid userId, string currentPassword, string newPassword);
    Task<(User? User, string? Token)> CreatePasswordResetAsync(string email, string? requestIp);
    Task<(bool Success, User? User, string? ErrorMessage)> ResetPasswordAsync(string token, string newPassword);
    Task<bool> VerifyPasswordAsync(Guid userId, string password);
}
