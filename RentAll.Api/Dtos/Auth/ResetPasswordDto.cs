namespace RentAll.Api.Dtos.Auth;

public class ResetPasswordDto
{
    public string Token { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (string.IsNullOrWhiteSpace(Token) || Token.Trim().Length > 200)
            return (false, "This reset link is invalid or has expired.");
        if (string.IsNullOrWhiteSpace(NewPassword))
            return (false, "New password is required.");
        if (NewPassword.Length < 8)
            return (false, "Password must be at least 8 characters.");
        if (NewPassword.Length > 128)
            return (false, "Password must be 128 characters or fewer.");

        return (true, null);
    }
}
