using RentAll.Domain.Enums;

namespace RentAll.Domain.Models.PaymentGateways;

/// <summary>An approved gateway charge (card or ACH) to record as a RentAll payment.</summary>
public sealed record PaymentGatewayPaymentToRecord(
    long TxId, decimal ApprovedAmount, decimal RequestedAmount, bool IsPartialApproval,
    string? CardLabel, string? TxnCode, string DescriptionPrefix, Guid CreatedBy, PaymentType PaymentType = PaymentType.CreditCard);
