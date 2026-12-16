using Moq;
using RentAll.Domain.Interfaces.Auth;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;

namespace RentAll.Test;

public class AuthManagerLoginTests
{
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IOrganizationRepository> _organizationRepository = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly Mock<IAuthTokenService> _tokenService = new();

    [Theory]
    [InlineData(false, false, false, "No user has this email")]
    [InlineData(true, true, false, "The password is wrong")]
    [InlineData(true, false, true, "The user is not active")]
    public async Task LoginAsync_Refused_ReturnsTheReason(bool userExists, bool isActive, bool passwordMatches, string expectedReason)
    {
        var user = userExists ? new User { UserId = Guid.NewGuid(), Email = "joe@rentall.com", PasswordHash = "hash", IsActive = isActive } : null;
        _userRepository.Setup(r => r.GetUserByEmailAsync("joe@rentall.com")).ReturnsAsync(user);
        _passwordHasher.Setup(h => h.VerifyPassword(It.IsAny<string>(), "hash")).Returns(passwordMatches);
        var manager = new AuthManager(_userRepository.Object, _organizationRepository.Object, _passwordHasher.Object, _tokenService.Object);

        var result = await manager.LoginAsync("joe@rentall.com", "Password1!");

        Assert.False(result.Success);
        Assert.Null(result.AccessToken);
        Assert.Equal(expectedReason, result.ErrorMessage);
    }
}
