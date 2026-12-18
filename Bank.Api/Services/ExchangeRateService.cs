using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bank.Api.Services;

public interface IExchangeRateService
{
    // How many RSD for 1 unit of the currency (1 for RSD). Null if the rate is not known.
    Task<decimal?> GetRsdRateAsync(string currency);
}

// Exchange rate from kurs.resenje.org (official NBS rates, free, no key). The middle rate is used.
// If the service can't be reached, a rate from appsettings.json is used so the payment still works.
public class ExchangeRateService : IExchangeRateService
{
    private readonly HttpClient httpClient;
    private readonly IConfiguration config;
    private readonly ILogger<ExchangeRateService> logger;

    public ExchangeRateService(HttpClient httpClient, IConfiguration config, ILogger<ExchangeRateService> logger)
    {
        this.httpClient = httpClient;
        this.config = config;
        this.logger = logger;
    }

    private class RateResponse
    {
        [JsonPropertyName("exchange_middle")]
        public decimal ExchangeMiddle { get; set; }
    }

    public async Task<decimal?> GetRsdRateAsync(string currency)
    {
        if (currency == "RSD")
        {
            return 1;
        }

        try
        {
            var rate = await httpClient.GetFromJsonAsync<RateResponse>($"/api/v1/currencies/{currency.ToLower()}/rates/today");
            if (rate != null && rate.ExchangeMiddle > 0)
            {
                return rate.ExchangeMiddle;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning(ex, "Exchange rate service is not reachable");
        }

        var fallback = config.GetValue<decimal?>($"ExchangeRates:Fallback:{currency}");
        logger.LogWarning("Using the fallback exchange rate for {Currency}: {Rate}", currency, fallback);
        return fallback;
    }
}
