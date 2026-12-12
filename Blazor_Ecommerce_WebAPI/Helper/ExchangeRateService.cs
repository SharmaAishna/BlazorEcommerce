using BlazorEcommerce_Common;
using EcommerceModel;
using System.Text.Json;

namespace Blazor_Ecommerce_WebAPI.Helper
{
    /// <summary>
    /// Daily exchange rates from the European Central Bank (via frankfurter.dev, no key needed),
    /// kept in memory for six hours. When the service cannot be reached the last rates are used,
    /// and with no rates at all the shop falls back to the base currency only.
    /// </summary>
    public class ExchangeRateService
    {
        public const string HttpClientName = "ExchangeRates";
        private static readonly TimeSpan CacheTime = TimeSpan.FromHours(6);

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ExchangeRateService> _logger;
        private readonly TimeProvider _time;
        private readonly SemaphoreSlim _lock = new(1, 1);
        private ExchangeRatesDTO? _rates;
        private DateTimeOffset _fetchedAt;

        public ExchangeRateService(IHttpClientFactory httpClientFactory, IConfiguration configuration,
            ILogger<ExchangeRateService> logger, TimeProvider time)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
            _time = time;
        }

        public async Task<ExchangeRatesDTO> GetRates()
        {
            if (_rates != null && _time.GetUtcNow() - _fetchedAt < CacheTime)
            {
                return _rates;
            }
            await _lock.WaitAsync();
            try
            {
                if (_rates == null || _time.GetUtcNow() - _fetchedAt >= CacheTime)
                {
                    var fresh = await Fetch();
                    if (fresh != null)
                    {
                        _rates = fresh;
                        _fetchedAt = _time.GetUtcNow();
                    }
                }
            }
            finally
            {
                _lock.Release();
            }
            return _rates ?? new ExchangeRatesDTO { Base = Currencies.Base, Rates = { [Currencies.Base] = 1 } };
        }

        /// <summary>The rate from the base currency to <paramref name="currency"/>, or null when unknown.</summary>
        public async Task<double?> GetRate(string currency)
        {
            var rates = await GetRates();
            return rates.Rates.TryGetValue(currency, out var rate) ? rate : null;
        }

        private async Task<ExchangeRatesDTO?> Fetch()
        {
            var others = string.Join(',', Currencies.Symbols.Keys.Where(c => c != Currencies.Base));
            var url = (_configuration["ExchangeRates:Url"] ?? "https://api.frankfurter.dev/v1/latest")
                + $"?base={Currencies.Base}&symbols={others}";
            try
            {
                var client = _httpClientFactory.CreateClient(HttpClientName);
                using var response = await client.GetAsync(url);
                response.EnsureSuccessStatusCode();
                using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
                var result = new ExchangeRatesDTO
                {
                    Base = Currencies.Base,
                    Date = json.RootElement.TryGetProperty("date", out var date) ? date.GetString() : null,
                    Rates = { [Currencies.Base] = 1 }
                };
                foreach (var rate in json.RootElement.GetProperty("rates").EnumerateObject())
                {
                    // Only currencies the shop supports, with a usable rate
                    if (Currencies.Normalize(rate.Name) is string code && rate.Value.TryGetDouble(out var value) && value > 0)
                    {
                        result.Rates[code] = value;
                    }
                }
                return result;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
            {
                _logger.LogWarning(ex, "Exchange rates could not be loaded from {Url}", url);
                return null;
            }
        }
    }
}
