namespace RentAll.Api.Dtos.Auth;

public class ForgotPasswordDto
{
    public string Email { get; set; } = string.Empty;

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (string.IsNullOrWhiteSpace(Email))
            return (false, "Email is required.");
        if (Email.Trim().Length > 250)
            return (false, "Email must be 250 characters or fewer.");

        return (true, null);
    }
}
