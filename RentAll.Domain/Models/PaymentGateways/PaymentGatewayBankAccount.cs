using RentAll.Domain.Enums;

namespace RentAll.Domain.Models.PaymentGateways;

/// <summary>A bank account to save with the provider, with no debit. The full numbers are passed straight through and never stored or logged by RentAll.</summary>
public class PaymentGatewayBankAccount
{
    public string RoutingNumber { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public BankAccountType AccountType { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address1 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Zip { get; set; }
    public string? ServiceDescription { get; set; }
    public string? ClientRefId { get; set; }
    public string? ReferenceGuid { get; set; }
}
