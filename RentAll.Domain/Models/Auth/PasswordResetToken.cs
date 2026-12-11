namespace RentAll.Domain.Models;

public class PasswordResetToken
{
    public Guid PasswordResetTokenId { get; set; }
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresOn { get; set; }
    public DateTimeOffset? UsedOn { get; set; }
    public string? RequestIp { get; set; }
    public DateTimeOffset CreatedOn { get; set; }

    public bool IsUsable => UsedOn == null && DateTimeOffset.UtcNow < ExpiresOn;
}
