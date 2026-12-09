namespace RentAll.Api.Dtos.Accounting.Invoices;

public class ExchangeRateResponseDto
{
    public string BaseCurrency { get; set; } = string.Empty;
    public string QuoteCurrency { get; set; } = string.Empty;
    public decimal Rate { get; set; }
    public DateOnly RateDate { get; set; }
    public DateTimeOffset RetrievedOn { get; set; }

    public ExchangeRateResponseDto(ExchangeRateQuote quote)
    {
        BaseCurrency = quote.BaseCurrency;
        QuoteCurrency = quote.QuoteCurrency;
        Rate = quote.Rate;
        RateDate = quote.RateDate;
        RetrievedOn = quote.RetrievedOn;
    }
}
