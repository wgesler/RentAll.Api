namespace RentAll.Domain.Models;

public class ExchangeRateQuote
{
    public string BaseCurrency { get; set; } = string.Empty;
    public string QuoteCurrency { get; set; } = string.Empty;
    public decimal Rate { get; set; }
    public DateOnly RateDate { get; set; }
    public DateTimeOffset RetrievedOn { get; set; }
}
