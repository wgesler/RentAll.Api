namespace RentAll.Api.Dtos.PaymentGateways;

/// <summary>What the pay-response page passes on from Number's redirect: the link token, plus ?TXID=..&amp;CID=..</summary>
public class PayResponseRequestDto
{
    public string Token { get; set; } = string.Empty;
    public long TxId { get; set; }
    public long ConsentId { get; set; }

    public PayResponseRequestDto(string? token, long txId, long consentId)
    {
        Token = (token ?? string.Empty).Trim();
        TxId = txId;
        ConsentId = consentId;
    }

    public (bool IsValid, string? ErrorMessage) IsValid()
    {
        var (tokenValid, tokenError) = PayRequestRequestDto.ValidateToken(Token);
        if (!tokenValid)
            return (false, tokenError);
        if (TxId < 0 || ConsentId < 0)
            return (false, "Your card could not be confirmed. Please contact us.");
        if (TxId == 0 && ConsentId == 0)
            return (false, "Your card could not be confirmed. Please contact us.");
        return (true, null);
    }
}
