using Microsoft.AspNetCore.Authorization;
using RentAll.Api.Dtos.Auth;
using RentAll.Api.Services;
using RentAll.Domain.Constants;
using RentAll.Domain.Managers;
using RentAll.Domain.Models.Common;
using System.Net;

namespace RentAll.Api.Controllers;

public partial class AuthController
{
    private const string ForgotPasswordMessage = "If an account exists for that email, we've sent a link to reset your password. The link expires in 15 minutes.";
    private static readonly TimeSpan PasswordResetRateWindow = TimeSpan.FromMinutes(15);

    #region Password Reset

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
    {
        if (dto == null)
            return BadRequest("Email is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Email is required.");

        var email = dto.Email.Trim();
        if (!IsValidEmail(email))
            return BadRequest("Please enter a valid email.");

        var clientIp = GetClientIp();
        if (!RequestRateLimiter.TryRecord("forgot-password-ip", clientIp, 10, PasswordResetRateWindow))
            return StatusCode(StatusCodes.Status429TooManyRequests, ErrorResponse("Too many requests. Please try again later."));

        // Same answer whether or not the email has an account, so the page cannot be used to find accounts.
        if (!RequestRateLimiter.TryRecord("forgot-password-email", email, 3, PasswordResetRateWindow))
            return Ok(new { message = ForgotPasswordMessage });

        try
        {
            var (user, token) = await _authManager.CreatePasswordResetAsync(email, clientIp);
            if (user != null && token != null)
                await SendSystemEmailAsync(user, "Reset your RentAll password", BuildPasswordResetHtml(user, BuildPasswordResetUrl(token)), BuildPasswordResetText(user, BuildPasswordResetUrl(token)));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending password reset email");
        }

        return Ok(new { message = ForgotPasswordMessage });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
    {
        if (dto == null)
            return BadRequest("Password information is required.");

        var (isValid, errorMessage) = dto.IsValid();
        if (!isValid)
            return BadRequest(errorMessage ?? "Invalid request data.");

        if (!RequestRateLimiter.TryRecord("reset-password-ip", GetClientIp(), 10, PasswordResetRateWindow))
            return StatusCode(StatusCodes.Status429TooManyRequests, ErrorResponse("Too many requests. Please try again later."));

        try
        {
            var (success, user, resetError) = await _authManager.ResetPasswordAsync(dto.Token, dto.NewPassword);
            if (!success || user == null)
                return BadRequest(resetError ?? "This reset link is invalid or has expired.");

            try
            {
                await SendSystemEmailAsync(user, "Your RentAll password was changed", BuildPasswordChangedHtml(user), BuildPasswordChangedText(user));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending password changed notice to user {UserId}", user.UserId);
            }

            return Ok(new { message = "Password updated successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resetting password");
            return StatusCode(500, new { message = "Your password could not be reset. Please try again later, or contact your administrator." });
        }
    }

    #endregion

    #region Password Reset Emails

    // Sent from the RentAll Exchange address with the system organization's SendGrid key (the same key Billing uses).
    private async Task SendSystemEmailAsync(User user, string subject, string html, string text)
    {
        var systemOrganization = await _organizationRepository.GetOrganizationByIdAsync(SystemConstants.SystemOrganizationId);
        var sendGridName = systemOrganization?.GetSendGridKeyVaultSecretName();
        if (string.IsNullOrWhiteSpace(sendGridName))
            throw new InvalidOperationException("The RentAll Exchange (system) organization has no SendGrid key (SuffixKeyName).");

        await _emailService.SendEmailAsync(sendGridName, new EmailMessage
        {
            FromRecipient = new EmailAddress { Email = SystemConstants.SystemUserOutboundEmail, Name = "RentAll Exchange" },
            ToRecipients = [new EmailAddress { Email = user.Email, Name = $"{user.FirstName} {user.LastName}".Trim() }],
            Subject = subject,
            HtmlContent = html,
            PlainTextContent = text
        });
    }

    private string BuildPasswordResetUrl(string token)
    {
        var baseUrl = (_appSettings.PublicAppBaseUrl ?? string.Empty).Trim().TrimEnd('/');
        if (string.IsNullOrWhiteSpace(baseUrl))
            throw new InvalidOperationException("AppSettings:PublicAppBaseUrl is not set.");

        return $"{baseUrl}/reset-password?token={Uri.EscapeDataString(token)}";
    }

    private static string BuildPasswordResetHtml(User user, string resetUrl)
    {
        var name = WebUtility.HtmlEncode(user.FirstName);
        var url = WebUtility.HtmlEncode(resetUrl);
        return
            $"<p>Hi {name},</p>" +
            "<p>We received a request to reset the password for your RentAll account.</p>" +
            $"<p><a href=\"{url}\" style=\"display:inline-block;padding:10px 18px;background:#3f51b5;color:#ffffff;text-decoration:none;border-radius:6px;font-weight:600;\">Reset Password</a></p>" +
            $"<p>Or copy this link into your browser:<br>{url}</p>" +
            $"<p>The link expires in {AuthManager.PasswordResetLinkMinutes} minutes and can be used once. If you didn't ask to reset your password, you can ignore this email; your password won't change.</p>" +
            "<p>RentAll Exchange</p>";
    }

    private static string BuildPasswordResetText(User user, string resetUrl)
    {
        return $"Hi {user.FirstName},\n\nWe received a request to reset the password for your RentAll account. Open this link to choose a new password:\n\n{resetUrl}\n\n" +
            $"The link expires in {AuthManager.PasswordResetLinkMinutes} minutes and can be used once. If you didn't ask to reset your password, you can ignore this email; your password won't change.\n\nRentAll Exchange";
    }

    private static string BuildPasswordChangedHtml(User user)
    {
        var name = WebUtility.HtmlEncode(user.FirstName);
        return
            $"<p>Hi {name},</p>" +
            "<p>The password for your RentAll account was just changed, and you were signed out on all devices.</p>" +
            $"<p>If this wasn't you, contact us right away at {WebUtility.HtmlEncode(SystemConstants.SystemUserOutboundEmail)} or 720-987-8089.</p>" +
            "<p>RentAll Exchange</p>";
    }

    private static string BuildPasswordChangedText(User user)
    {
        return $"Hi {user.FirstName},\n\nThe password for your RentAll account was just changed, and you were signed out on all devices.\n\n" +
            $"If this wasn't you, contact us right away at {SystemConstants.SystemUserOutboundEmail} or 720-987-8089.\n\nRentAll Exchange";
    }

    #endregion
}
