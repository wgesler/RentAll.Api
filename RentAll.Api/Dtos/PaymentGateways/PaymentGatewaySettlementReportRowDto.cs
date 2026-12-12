using RentAll.Domain.Models.PaymentGateways;

namespace RentAll.Api.Dtos.PaymentGateways;

/// <summary>A Number settlement batch.</summary>
public class PaymentGatewaySettlementReportRowDto
{
    public long Id { get; set; }
    public long BatchNo { get; set; }
    public decimal Amount { get; set; }
    public int Records { get; set; }
    public string? Code { get; set; }
    public string? SettleResponse { get; set; }
    public string? BatchOpen { get; set; }
    public string? BatchClose { get; set; }
    public DateTimeOffset? CreatedOn { get; set; }
    public DateTimeOffset? FinishedOn { get; set; }
    public string? CreatedBy { get; set; }

    public PaymentGatewaySettlementReportRowDto(PaymentGatewaySettlement batch)
    {
        Id = batch.Id;
        BatchNo = batch.BatchNo;
        Amount = batch.Amount;
        Records = batch.Records;
        Code = batch.Code;
        SettleResponse = batch.SettleResponse;
        BatchOpen = batch.BatchOpen;
        BatchClose = batch.BatchClose;
        CreatedOn = batch.CreatedOn;
        FinishedOn = batch.FinishedOn;
        CreatedBy = batch.CreatedBy;
    }
}
