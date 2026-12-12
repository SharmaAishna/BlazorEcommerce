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

        public IReadOnlyList<string> Available =>
            Currencies.Symbols.Keys.Where(_rates.ContainsKey).ToList();

        public Task InitAsync() => _init ??= Load();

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

            // A currency the visitor chose before wins over the browser's country
            var saved = Currencies.Normalize(await _localStorage.GetItemAsync<string>(StorageKey));
            if (saved != null && _rates.ContainsKey(saved))
            {
                Code = saved;
                return;
            }
            try
            {
                var languages = await _jsRuntime.InvokeAsync<string[]>("getBrowserLanguages");
                var detected = Currencies.ForLanguages(languages);
                Code = _rates.ContainsKey(detected) ? detected : Currencies.Base;
            }
            catch (JSException)
            {
                Code = Currencies.Base;
            }
        }

        public async Task SetCurrency(string code)
        {
            var normalized = Currencies.Normalize(code);
            if (normalized != null && _rates.ContainsKey(normalized))
            {
                Code = normalized;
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
