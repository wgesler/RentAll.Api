using RentAll.Domain.Models;

namespace RentAll.Domain.Interfaces.Services;

public interface IExchangeRateService
{
    Task<ExchangeRateQuote> GetRateToUsdAsync(string currencyCode, CancellationToken cancellationToken = default);
}
