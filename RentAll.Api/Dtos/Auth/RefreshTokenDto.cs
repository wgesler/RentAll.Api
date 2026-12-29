namespace RentAll.Api.Dtos.Auth;

public class RefreshTokenDto
{
    public string RefreshToken { get; set; } = string.Empty;

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        if (string.IsNullOrWhiteSpace(RefreshToken))
            return (false, "Refresh token is required.");

        return (true, null);
    }
}
