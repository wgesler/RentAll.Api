using RentAll.Domain.Models.Accounting;
using RentAll.Domain.Models.PaymentGateways;

namespace RentAll.Api.Dtos.Reservations.Reservations;

/// <summary>
/// Everything Number returned for a saved-card charge, plus the payment recorded for it, so staff can see exactly
/// what happened (shown in the charge result dialog).
/// </summary>
public class ChargeCardOnFileResponseDto
{
    public string Status { get; set; } = string.Empty;
    public bool Approved { get; set; }
    public long TransactionId { get; set; }
    public decimal RequestedAmount { get; set; }
    public decimal ApprovedAmount { get; set; }
    public bool IsPartialApproval { get; set; }
    public Guid? PaymentId { get; set; }
    public string? PaymentCode { get; set; }
    public string? CardLabel { get; set; }
    public decimal ChargeAmount { get; set; }
    public decimal SurchargePercent { get; set; }
    public decimal SurchargeAmount { get; set; }

    public int NumberCode { get; set; }
    public string? NumberError { get; set; }
    public string? NumberResponse { get; set; }
    public string? TxnCode { get; set; }
    public string? AvsResult { get; set; }
    public string? CvvResult { get; set; }
    public string? CodeMeaning { get; set; }
    public string? SuggestedAction { get; set; }
    public string? Message { get; set; }

    /// <param name="result">Number's answer to the charge.</param>
    /// <param name="requestedAmount">What staff asked to charge.</param>
    /// <param name="approvedAmount">What Number approved (0 when declined or unclear).</param>
    /// <param name="cardLabel">The card charged, e.g. "Visa ending 0939".</param>
    /// <param name="payment">The payment recorded for it, if one was.</param>
    /// <param name="message">A RentAll note to show with Number's response.</param>
    public ChargeCardOnFileResponseDto(PaymentGatewayChargeResult result, decimal requestedAmount, decimal approvedAmount, string? cardLabel, Payment? payment = null, string? message = null)
    {
        Approved = result.Approved;
        TransactionId = result.TxId;
        RequestedAmount = requestedAmount;
        ApprovedAmount = approvedAmount;
        IsPartialApproval = result.Approved && (result.IsPartialApproval || (approvedAmount > 0 && approvedAmount < requestedAmount));
        Status = !result.FunctionOk && !result.Approved ? "Error"
            : !result.Approved ? "Declined"
            : IsPartialApproval ? "PartiallyApproved"
            : "Approved";
        PaymentId = payment?.PaymentId;
        PaymentCode = payment?.PaymentCode;
        CardLabel = cardLabel;

        NumberCode = result.ErrCode;
        NumberError = NumberResponseCodes.Readable(result.ErrMsg);
        NumberResponse = NumberResponseCodes.Readable(result.RespMsg);
        TxnCode = result.TxnCode;
        AvsResult = result.AvsResult;
        CvvResult = result.CvvResult;
        var described = NumberResponseCodes.Describe(result.ErrCode);
        if (described != null && (result.ErrCode != 0 || !result.Approved))
        {
            CodeMeaning = described.Value.Meaning;
            SuggestedAction = described.Value.Action;
        }
        Message = message;
    }
}
