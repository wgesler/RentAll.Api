using RentAll.Domain.Enums;

namespace RentAll.Domain.Models.PaymentGateways;

/// <summary>What happened when the Payment Request email was sent.</summary>
public class PaymentRequestEmailOutcome
{
    /// <summary>Set when the email can't be sent (bad request): nothing was created or sent.</summary>
    public string? ErrorMessage { get; set; }
    /// <summary>Set when something it needs was not found.</summary>
    public string? NotFoundMessage { get; set; }
    public string PaymentUrl { get; set; } = string.Empty;
    public EmailStatus EmailStatus { get; set; }
    public string? LastError { get; set; }
}
