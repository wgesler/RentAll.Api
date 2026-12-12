using RentAll.Domain.Models.Accounting;
using RentAll.Domain.Models.PaymentGateways;

namespace RentAll.Api.Dtos.PaymentGateways;

/// <summary>A Number transaction and the RentAll payment recorded for it (null when RentAll has none).</summary>
public class PaymentGatewayTransactionReportRowDto
{
    public long TxId { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string? TxType { get; set; }
    public string? Status { get; set; }
    public DateTimeOffset? CreatedOn { get; set; }
    public DateTimeOffset? SettledOn { get; set; }
    public DateTimeOffset? ResolvedOn { get; set; }
    public decimal Amount { get; set; }
    public decimal Surcharge { get; set; }
    public bool IsPartialApproval { get; set; }
    public decimal? AuthorizedAmount { get; set; }
    public string? AccountHolder { get; set; }
    public string? AccountLast4 { get; set; }
    public string? CardType { get; set; }
    public string? ApprovalCode { get; set; }
    public long ConsentId { get; set; }
    public long BatchNo { get; set; }
    public string? Origin { get; set; }
    public string? RefId { get; set; }
    public string? ReturnReason { get; set; }

    public Guid? PaymentId { get; set; }
    public string? PaymentCode { get; set; }
    public DateOnly? PaymentDate { get; set; }
    public decimal? PaymentAmount { get; set; }
    /// <summary>False when the RentAll payment was deleted (soft delete).</summary>
    public bool? PaymentIsActive { get; set; }
    public string? InvoiceCodes { get; set; }

    public PaymentGatewayTransactionReportRowDto(PaymentGatewayTransaction transaction, NumberPaymentMatch? payment)
    {
        TxId = transaction.TxId;
        Kind = transaction.Kind;
        TxType = transaction.TxType;
        Status = transaction.Status;
        CreatedOn = transaction.CreatedOn;
        SettledOn = transaction.SettledOn;
        ResolvedOn = transaction.ResolvedOn;
        Amount = transaction.Amount;
        Surcharge = transaction.Surcharge;
        IsPartialApproval = transaction.IsPartialApproval;
        AuthorizedAmount = transaction.AuthorizedAmount;
        AccountHolder = transaction.AccountHolder;
        AccountLast4 = transaction.AccountLast4;
        CardType = transaction.CardType;
        ApprovalCode = transaction.ApprovalCode;
        ConsentId = transaction.ConsentId;
        BatchNo = transaction.BatchNo;
        Origin = transaction.Origin;
        RefId = transaction.RefId;
        ReturnReason = transaction.ReturnReason;
        PaymentId = payment?.PaymentId;
        PaymentCode = payment?.PaymentCode;
        PaymentDate = payment?.PaymentDate;
        PaymentAmount = payment?.Amount;
        PaymentIsActive = payment?.IsActive;
        InvoiceCodes = payment?.InvoiceCodes;
    }
}
