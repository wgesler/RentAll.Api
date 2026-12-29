namespace RentAll.Api.Dtos.Common;

/// <summary>The public Contact Us form on the RentAll home page.</summary>
public class ContactUsRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Comments { get; set; } = string.Empty;

    /// <summary>Hidden field people never see; bots that fill it in are ignored.</summary>
    public string? Website { get; set; }

    public bool IsBot => !string.IsNullOrWhiteSpace(Website);

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        var name = (Name ?? string.Empty).Trim();
        var comments = (Comments ?? string.Empty).Trim();

        if (name.Length == 0)
            return (false, "Name is required.");
        if (name.Length > 100)
            return (false, "Name must be 100 characters or fewer.");
        if (string.IsNullOrWhiteSpace(Email))
            return (false, "Email is required.");
        if (Email.Trim().Length > 254)
            return (false, "Email must be 254 characters or fewer.");
        if (comments.Length == 0)
            return (false, "Comments are required.");
        if (comments.Length > 4000)
            return (false, "Comments must be 4000 characters or fewer.");

        return (true, null);
    }
}
