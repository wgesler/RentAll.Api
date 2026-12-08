using Microsoft.Extensions.Options;
using RentAll.Domain.Configuration;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Models;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;

namespace RentAll.Infrastructure.Services;

public class ExchangeRateService : IExchangeRateService
{
    private const string UsdCode = "USD";
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly ExchangeRateSettings _settings;
    private readonly IHttpClientFactory _httpClientFactory;

    public ExchangeRateService(IOptions<ExchangeRateSettings> settings, IHttpClientFactory httpClientFactory)
    {
        _settings = settings?.Value ?? throw new ArgumentNullException(nameof(settings));
        _httpClientFactory = httpClientFactory;
    }

    public async Task<ExchangeRateQuote> GetRateToUsdAsync(string currencyCode, CancellationToken cancellationToken = default)
    {
        var code = (currencyCode ?? string.Empty).Trim().ToUpperInvariant();
        if (code.Length != 3)
            throw new InvalidOperationException($"'{currencyCode}' is not a valid currency code.");

        if (code == UsdCode)
            return new ExchangeRateQuote { BaseCurrency = UsdCode, QuoteCurrency = UsdCode, Rate = 1m, RateDate = DateOnly.FromDateTime(DateTime.UtcNow), RetrievedOn = DateTimeOffset.UtcNow };

        if (string.IsNullOrWhiteSpace(_settings.BaseUrl))
            throw new InvalidOperationException("ExchangeRateSettings:BaseUrl is not configured.");

        var url = $"{_settings.BaseUrl.TrimEnd('/')}/rate/{code}/{UsdCode}";
        FrankfurterRate? body;
        try
        {
            var client = _httpClientFactory.CreateClient(nameof(ExchangeRateService));
            using var response = await client.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var detail = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new InvalidOperationException($"Exchange rate service returned {(int)response.StatusCode} for {code} to {UsdCode}. {detail}".Trim());
            }

            body = await response.Content.ReadFromJsonAsync<FrankfurterRate>(JsonOptions, cancellationToken);
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            throw new InvalidOperationException($"Exchange rate service could not be reached for {code} to {UsdCode}.", ex);
        }

        if (body == null || body.Rate <= 0 || !DateOnly.TryParseExact(body.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var rateDate))
            throw new InvalidOperationException($"Exchange rate service returned no usable rate for {code} to {UsdCode}.");

        return new ExchangeRateQuote { BaseCurrency = code, QuoteCurrency = UsdCode, Rate = body.Rate, RateDate = rateDate, RetrievedOn = DateTimeOffset.UtcNow };
    }

    private sealed class FrankfurterRate
    {
        public string? Date { get; set; }
        public string? Base { get; set; }
        public string? Quote { get; set; }
        public decimal Rate { get; set; }
    }
}
