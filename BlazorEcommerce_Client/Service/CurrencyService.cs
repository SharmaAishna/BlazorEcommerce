using BlazorEcommerce_Client.Service.IService;
using BlazorEcommerce_Common;
using Blazored.LocalStorage;
using EcommerceModel;
using Microsoft.JSInterop;
using System.Net.Http.Json;

namespace BlazorEcommerce_Client.Service
{
    public class CurrencyService : ICurrencyService
    {
        private const string StorageKey = "Currency";
        private readonly HttpClient _httpClient;
        private readonly IJSRuntime _jsRuntime;
        private readonly ILocalStorageService _localStorage;
        private Task? _init;
        private Dictionary<string, double> _rates = new() { [Currencies.Base] = 1 };

        public CurrencyService(HttpClient httpClient, IJSRuntime jsRuntime, ILocalStorageService localStorage)
        {
            _httpClient = httpClient;
            _jsRuntime = jsRuntime;
            _localStorage = localStorage;
        }

        public string Code { get; private set; } = Currencies.Base;

        /// <summary>Where the visitor is, from the time zone or the browser languages</summary>
        private Country? _home;

        public Country Country { get; private set; } = Countries.Find("GB")!;

        public IReadOnlyList<string> Available =>
            Currencies.Symbols.Keys.Where(_rates.ContainsKey).ToList();

        /// <summary>How long a page waits for the currency before it carries on in pounds</summary>
        internal static TimeSpan WaitLimit { get; set; } = TimeSpan.FromSeconds(5);

        public async Task InitAsync()
        {
            var init = _init ??= Load();
            if (await Task.WhenAny(init, Task.Delay(WaitLimit)) != init)
            {
                // Still loading: show the page in pounds now. The load carries on, and the
                // next page uses the visitor's currency once it is ready.
                return;
            }
            if (init.IsFaulted)
            {
                // Try again on the next page instead of failing every page from now on
                _init = null;
            }
        }

        private async Task Load()
        {
            try
            {
                var rates = await _httpClient.GetFromJsonAsync<ExchangeRatesDTO>("api/currency/rates");
                if (rates?.Rates?.Count > 0)
                {
                    _rates = rates.Rates;
                }
            }
            catch (Exception)
            {
                // Without rates the shop still works, in GBP only
            }

            _home = await DetectCountry();

            // A currency the visitor chose before wins over their location
            var saved = Currencies.Normalize(await ReadSavedCurrency());
            Code = saved != null && _rates.ContainsKey(saved) ? saved
                : _rates.ContainsKey(_home.Currency) ? _home.Currency
                : Currencies.Base;
            Country = Countries.ForCurrency(Code, _home);
        }

        private async Task<string?> ReadSavedCurrency()
        {
            try
            {
                return await _localStorage.GetItemAsync<string>(StorageKey);
            }
            catch (Exception)
            {
                // A damaged saved value must not stop the shop: fall back to the location
                return null;
            }
        }

        private async Task<Country> DetectCountry()
        {
            try
            {
                var timeZone = await _jsRuntime.InvokeAsync<string>("getTimeZone");
                var languages = await _jsRuntime.InvokeAsync<string[]>("getBrowserLanguages");
                return Countries.Detect(timeZone, languages);
            }
            catch (Exception)
            {
                // Any browser problem: fall back to the default country
                return Countries.Detect(null, null);
            }
        }

        public async Task SetCurrency(string code)
        {
            var normalized = Currencies.Normalize(code);
            if (normalized != null && _rates.ContainsKey(normalized))
            {
                Code = normalized;
                Country = Countries.ForCurrency(normalized, _home);
                await _localStorage.SetItemAsync(StorageKey, normalized);
            }
        }

        private double Convert(double basePrice) => Currencies.Convert(basePrice, _rates[Code]);

        public string Format(double basePrice) => Currencies.Format(Convert(basePrice), Code);

        public string FormatLine(double basePrice, int count) => Currencies.Format(Convert(basePrice) * count, Code);

        public string FormatTotal(IEnumerable<(double BasePrice, int Count)> lines) =>
            Currencies.Format(lines.Sum(l => Convert(l.BasePrice) * l.Count), Code);
    }
}
