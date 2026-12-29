using Microsoft.AspNetCore.Authorization;
using RentAll.Api.Dtos.Auth;

namespace RentAll.Api.Controllers;

public partial class AuthController
{
    #region Post

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginDto loginDto)
    {
        if (loginDto == null)
            return BadRequest("Login information is required.");

        var (isValid, errorMessage) = loginDto.IsValid();
        if (!isValid)
        {
            LogFailedLogin(loginDto.Username, null, "The email or password was blank");
            return BadRequest(errorMessage ?? "Email and password are required.");
        }

        var (success, user, accessToken, refreshToken, failureReason) = await _authManager.LoginAsync(loginDto.Username, loginDto.Password);

        if (!success || user == null || accessToken == null || refreshToken == null)
        {
            LogFailedLogin(loginDto.Username, user, failureReason ?? "The sign-in could not be created");
            return Unauthorized("Invalid email or password. Please try again.");
        }

        var expiresIn = GetExpiresInSeconds();
        var response = new AuthResponseDto(accessToken, refreshToken, expiresIn);
        return Ok(response);
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterDto registerDto)
    {
        if (registerDto == null)
            return BadRequest("Registration information is required.");

        var (isValid, validationError) = registerDto.IsValid();
        if (!isValid)
            return BadRequest(validationError ?? "First, last, email, and password are required.");

        var (success, user, accessToken, refreshToken, errorMessage) = await _authManager.RegisterAsync(
            registerDto.OrganizationId, registerDto.FirstName, registerDto.LastName, registerDto.Email, registerDto.Password);

        if (!success || user == null || accessToken == null || refreshToken == null)
            return BadRequest(errorMessage ?? "The user could not be saved. Please review the information and try again.");

        var expiresIn = GetExpiresInSeconds();
        var response = new AuthResponseDto(accessToken, refreshToken, expiresIn);
        return Ok(response);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenDto refreshTokenDto)
    {
        if (refreshTokenDto == null)
            return BadRequest("Refresh token is required.");

        var (isValid, validationError) = refreshTokenDto.IsValid();
        if (!isValid)
            return BadRequest(validationError ?? "Please log in again.");

        var (success, user, accessToken, refreshToken, errorMessage) = await _authManager.RefreshTokenAsync(refreshTokenDto.RefreshToken);

        if (!success || user == null || accessToken == null || refreshToken == null)
            return Unauthorized(errorMessage ?? "Invalid refresh token.");

        var expiresIn = GetExpiresInSeconds();
        var response = new AuthResponseDto(accessToken, refreshToken, expiresIn);
        return Ok(response);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenDto refreshTokenDto)
    {
        if (refreshTokenDto == null)
            return BadRequest("Refresh token is required.");

        var (isValid, errorMessage) = refreshTokenDto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Refresh token is required.");

        var success = await _authManager.LogoutAsync(refreshTokenDto.RefreshToken);

        if (!success)
            return BadRequest("You could not be logged out. Please try again.");

        return Ok(new { message = "Logged out successfully" });
    }

    [HttpPost("confirm-password")]
    public async Task<IActionResult> ConfirmPassword([FromBody] ConfirmPasswordDto dto)
    {
        if (dto == null)
            return BadRequest("Password information is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var currentUserId = CurrentUser;
            if (currentUserId == Guid.Empty)
                return Unauthorized("Please log in again.");

            var isValidPassword = await _authManager.VerifyPasswordAsync(currentUserId, dto.Password);
            if (!isValidPassword)
                return Unauthorized("The password is incorrect. Please try again.");

            return Ok(new { isConfirmed = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error confirming password");
            return StatusCode(500, new { message = "Your password could not be confirmed." });
        }
    }

    #endregion

    #region Put

    [HttpPut("password")]
    public async Task<IActionResult> UpdatePassword([FromBody] UpdatePasswordDto dto)
    {
        if (dto == null)
            return BadRequest("Password information is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        try
        {
            var currentUserId = CurrentUser;
            if (currentUserId == Guid.Empty)
                return Unauthorized("Please log in again.");

            var (success, updateError) = await _authManager.UpdatePasswordAsync(currentUserId, dto.Password, dto.NewPassword);

            if (!success)
                return BadRequest(updateError ?? "The password could not be updated. Please try again.");

            return Ok(new { message = "Password updated successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating password");
            return StatusCode(500, new { message = "Your password could not be updated." });
        }
    }

    #endregion

    /// <summary>Records a refused login in the Application Log, with the device it came from. Never the password.</summary>
    private void LogFailedLogin(string email, User? user, string reason)
    {
        if (user != null)
            SetApplicationLogContext(user.OrganizationId);

        // An unknown email has no organization, so every administrator can see its entry: show only enough to recognize it.
        var shownEmail = user?.Email ?? MaskEmail(email);
        var device = Request.Headers.UserAgent.ToString();
        _logger.LogError("Login failed for {Email}: {Reason}. Device: {Device}", shownEmail, reason, string.IsNullOrWhiteSpace(device) ? "unknown" : device[..Math.Min(device.Length, 300)]);
    }

    private static string MaskEmail(string? email)
    {
        var clean = (email ?? string.Empty).Trim();
        if (clean.Length == 0)
            return "(blank)";

        var at = clean.LastIndexOf('@');
        return at <= 0 ? "(not an email address)" : $"{clean[..Math.Min(2, at)]}***{clean[at..]}";
    }
}
