using RentAll.Domain.Helpers;
using RentAll.Domain.Interfaces.Auth;
using RentAll.Domain.Interfaces.Managers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Models;
using System.Security.Cryptography;
using System.Text;

namespace RentAll.Domain.Managers;

public class AuthManager : IAuthManager
{
    private readonly IUserRepository _userRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuthTokenService _tokenService;

    public AuthManager(
        IUserRepository userRepository,
        IOrganizationRepository organizationRepository,
        IPasswordHasher passwordHasher,
        IAuthTokenService tokenService)
    {
        _userRepository = userRepository;
        _organizationRepository = organizationRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<(bool Success, User? User, string? AccessToken, string? RefreshToken, string? ErrorMessage)> LoginAsync(string email, string password)
    {
        var user = await _userRepository.GetUserByEmailAsync(email);

        // The reason is for the log only; the person signing in always gets the same message. The user comes back on a failure so the log knows the organization.
        if (user == null)
            return (false, null, null, null, "No user has this email");

        if (!VerifyPasswordAllowingEntityCodePadding(password, user.PasswordHash))
            return (false, user, null, null, "The password is wrong");

        if (!user.IsActive)
            return (false, user, null, null, "The user is not active");

        var enabledFeatures = await GetEnabledFeaturesClaimAsync(user.OrganizationId);
        var accessToken = _tokenService.GenerateToken(user, enabledFeatures);
        var refreshToken = await CreateRefreshTokenAsync(user.UserId);
        var now = DateTimeOffset.UtcNow;
        await _userRepository.UpdateAuthActivityByIdAsync(user.UserId, lastLoginOn: now, lastSeenOn: now);

        return (true, user, accessToken, refreshToken, null);
    }

    public async Task<(bool Success, User? User, string? AccessToken, string? RefreshToken, string? ErrorMessage)> RegisterAsync(Guid organizationId, string firstName, string lastName, string email, string password)
    {
        if (await _userRepository.ExistsByEmailAsync(email))
            return (false, null, null, null, "Email already exists");

        var passwordHash = _passwordHasher.HashPassword(password);
        var user = new User
        {
            OrganizationId = organizationId,
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            PasswordHash = passwordHash,
            IsActive = true,
            CreatedBy = Guid.Empty
        };

        var createdUser = await _userRepository.CreateAsync(user);
        var enabledFeatures = await GetEnabledFeaturesClaimAsync(createdUser.OrganizationId);
        var accessToken = _tokenService.GenerateToken(createdUser, enabledFeatures);
        var refreshToken = await CreateRefreshTokenAsync(createdUser.UserId);

        return (true, createdUser, accessToken, refreshToken, null);
    }

    private async Task<string> CreateRefreshTokenAsync(Guid userId)
    {
        var refreshToken = GenerateRefreshToken();
        var tokenHash = HashRefreshToken(refreshToken);

        var storedToken = new RefreshToken
        {
            UserId = userId,
            TokenHash = tokenHash,
            ExpiresOn = DateTimeOffset.UtcNow.AddDays(7), // 7 days expiration
            CreatedOn = DateTimeOffset.UtcNow
        };

        await _userRepository.CreateRefreshTokenAsync(storedToken);
        return refreshToken;
    }

    public async Task<(bool Success, User? User, string? AccessToken, string? RefreshToken, string? ErrorMessage)> RefreshTokenAsync(string refreshToken)
    {
        // Hash the provided refresh token to look it up
        var tokenHash = HashRefreshToken(refreshToken);

        // Look up the refresh token
        var storedToken = await _userRepository.GetRefreshTokenByTokenHashAsync(tokenHash);
        if (storedToken == null || !storedToken.IsActive)
            return (false, null, null, null, "Invalid or expired refresh token");

        // Get the user
        var user = await _userRepository.GetUserByIdAsync(storedToken.UserId);
        if (user == null)
            return (false, null, null, null, "User not found");

        var enabledFeatures = await GetEnabledFeaturesClaimAsync(user.OrganizationId);
        var accessToken = _tokenService.GenerateToken(user, enabledFeatures);

        // Generate new refresh token
        var newRefreshToken = GenerateRefreshToken();
        var newTokenHash = HashRefreshToken(newRefreshToken);

        // Create new refresh token in database
        var newStoredToken = new RefreshToken
        {
            RefreshTokenId = Guid.NewGuid(),
            UserId = user.UserId,
            TokenHash = newTokenHash,
            ExpiresOn = DateTimeOffset.UtcNow.AddDays(7), // 7 days expiration
            CreatedOn = DateTimeOffset.UtcNow
        };

        await _userRepository.CreateRefreshTokenAsync(newStoredToken);
        await _userRepository.UpdateAuthActivityByIdAsync(user.UserId, lastSeenOn: DateTimeOffset.UtcNow);

        // Delete the old refresh token
        await _userRepository.DeleteRefreshTokenByIdAsync(storedToken.RefreshTokenId);

        return (true, user, accessToken, newRefreshToken, null);
    }

    private static string GenerateRefreshToken()
    {
        var randomBytes = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        return Convert.ToBase64String(randomBytes);
    }

    public async Task<bool> LogoutAsync(string refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return false;

        // Hash the provided refresh token to look it up
        var tokenHash = HashRefreshToken(refreshToken);

        // Look up the refresh token
        var storedToken = await _userRepository.GetRefreshTokenByTokenHashAsync(tokenHash);
        if (storedToken == null)
            return false; // Token not found, but we'll return success to avoid information leakage

        // Delete the refresh token
        await _userRepository.DeleteRefreshTokenByIdAsync(storedToken.RefreshTokenId);
        await _userRepository.UpdateAuthActivityByIdAsync(storedToken.UserId, lastLogoutOn: DateTimeOffset.UtcNow);
        return true;
    }

    public async Task<(bool Success, string? ErrorMessage)> UpdatePasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        if (string.IsNullOrWhiteSpace(currentPassword))
            return (false, "Current password is required.");

        if (string.IsNullOrWhiteSpace(newPassword))
            return (false, "New password is required.");

        var user = await _userRepository.GetUserByIdAsync(userId);
        if (user == null)
            return (false, "Your user account could not be found. Please contact your administrator.");

        if (!VerifyPasswordAllowingEntityCodePadding(currentPassword, user.PasswordHash))
            return (false, "The current password is incorrect. Please try again.");

        var newPasswordHash = _passwordHasher.HashPassword(newPassword);
        user.PasswordHash = newPasswordHash;
        user.ModifiedBy = userId; // User is updating their own password

        await _userRepository.UpdateByIdAsync(user);
        return (true, null);
    }

    #region Password Reset
    public const int PasswordResetLinkMinutes = 15;

    /// <summary>Creates a one-time reset link token for an active user; returns no user when the email has no active account.</summary>
    public async Task<(User? User, string? Token)> CreatePasswordResetAsync(string email, string? requestIp)
    {
        if (string.IsNullOrWhiteSpace(email))
            return (null, null);

        var user = await _userRepository.GetUserByEmailAsync(email.Trim());
        if (user == null || !user.IsActive)
            return (null, null);

        var token = GeneratePasswordResetToken();
        await _userRepository.CreatePasswordResetTokenAsync(new PasswordResetToken
        {
            UserId = user.UserId,
            TokenHash = HashRefreshToken(token),
            ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(PasswordResetLinkMinutes),
            RequestIp = requestIp
        });

        return (user, token);
    }

    /// <summary>Sets a new password from a reset link, uses up the link, and signs the user out everywhere.</summary>
    public async Task<(bool Success, User? User, string? ErrorMessage)> ResetPasswordAsync(string token, string newPassword)
    {
        const string invalidLink = "This reset link is invalid or has expired.";
        if (string.IsNullOrWhiteSpace(token))
            return (false, null, invalidLink);
        if (string.IsNullOrWhiteSpace(newPassword))
            return (false, null, "New password is required.");

        var storedToken = await _userRepository.GetPasswordResetTokenByTokenHashAsync(HashRefreshToken(token.Trim()));
        if (storedToken == null || !storedToken.IsUsable)
            return (false, null, invalidLink);

        var user = await _userRepository.GetUserByIdAsync(storedToken.UserId);
        if (user == null || !user.IsActive)
            return (false, null, invalidLink);

        // Marking the link used first means a second, simultaneous use of the same link fails.
        if (!await _userRepository.MarkPasswordResetTokenUsedAsync(storedToken.PasswordResetTokenId))
            return (false, null, invalidLink);

        user.PasswordHash = _passwordHasher.HashPassword(newPassword);
        user.ModifiedBy = user.UserId;
        await _userRepository.UpdateByIdAsync(user);

        foreach (var refreshToken in await _userRepository.GetRefreshTokensByUserIdAsync(user.UserId))
            await _userRepository.DeleteRefreshTokenByIdAsync(refreshToken.RefreshTokenId);

        return (true, user, null);
    }

    private static string GeneratePasswordResetToken()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    }
    #endregion

    public async Task<bool> VerifyPasswordAsync(Guid userId, string password)
    {
        if (userId == Guid.Empty || string.IsNullOrWhiteSpace(password))
            return false;

        var user = await _userRepository.GetUserByIdAsync(userId);
        if (user == null || string.IsNullOrWhiteSpace(user.PasswordHash))
            return false;

        return VerifyPasswordAllowingEntityCodePadding(password, user.PasswordHash);
    }

    private bool VerifyPasswordAllowingEntityCodePadding(string password, string passwordHash)
    {
        foreach (var candidate in EntityCodeFormatting.GetLoginPasswordAlternates(password))
        {
            if (_passwordHasher.VerifyPassword(candidate, passwordHash))
                return true;
        }

        return false;
    }

    private static string HashRefreshToken(string token)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(token);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hash);
    }

    private async Task<string> GetEnabledFeaturesClaimAsync(Guid organizationId)
    {
        if (organizationId == Guid.Empty)
            return string.Empty;

        var features = await _organizationRepository.GetFeaturesByOrganizationIdAsync(organizationId);
        var enabledTypeIds = features
            .Where(feature => feature.HasAccess)
            .Select(feature => (int)feature.FeatureTypeId)
            .Distinct()
            .OrderBy(id => id);

        return string.Join(",", enabledTypeIds);
    }
}
