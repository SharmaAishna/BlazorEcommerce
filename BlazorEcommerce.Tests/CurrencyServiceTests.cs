using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using BlazorEcommerce_Client.Service;
using Blazored.LocalStorage;
using Microsoft.JSInterop;

namespace BlazorEcommerce.Tests;

public class CurrencyServiceTests
{
    [Fact]
    public async Task InitAsync_CarriesOnInPoundsWhenTheBrowserNeverAnswers()
    {
        CurrencyService.WaitLimit = TimeSpan.FromMilliseconds(200);
        var currency = new CurrencyService(RatesClient(), new SilentBrowser(), FakeStorage.Returning(null));

        var init = currency.InitAsync();
        var finished = await Task.WhenAny(init, Task.Delay(TimeSpan.FromSeconds(5)));

        Assert.Same(init, finished);
        Assert.Equal("GBP", currency.Code);
    }

    [Fact]
    public async Task InitAsync_UsesTheLocationWhenTheSavedCurrencyIsDamaged()
    {
        var currency = new CurrencyService(RatesClient(), new Browser("Europe/Amsterdam"), FakeStorage.Throwing(new JsonException("bad value")));

        await currency.InitAsync();

        Assert.Equal("EUR", currency.Code);
    }

    [Fact]
    public async Task InitAsync_FallsBackToTheDefaultCountryOnAnyBrowserError()
    {
        var currency = new CurrencyService(RatesClient(), new BrokenBrowser(), FakeStorage.Returning(null));

        await currency.InitAsync();

        Assert.Equal("GBP", currency.Code);
        Assert.Equal("GB", currency.Country.Code);
    }

    private static HttpClient RatesClient() =>
        new(new RatesHandler()) { BaseAddress = new Uri("https://api.test/") };

    private sealed class RatesHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"base":"GBP","rates":{"GBP":1,"EUR":1.2,"USD":1.3}}""", Encoding.UTF8, "application/json")
            });
    }

    /// <summary>A browser whose JavaScript calls never finish</summary>
    private sealed class SilentBrowser : IJSRuntime
    {
        public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args) =>
            new(new TaskCompletionSource<T>().Task);
        public ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken ct, object?[]? args) =>
            InvokeAsync<T>(identifier, args);
    }

    /// <summary>A browser whose JavaScript calls fail with an error that is not a JSException</summary>
    private sealed class BrokenBrowser : IJSRuntime
    {
        public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args) =>
            throw new InvalidOperationException("JavaScript is not ready");
        public ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken ct, object?[]? args) =>
            InvokeAsync<T>(identifier, args);
    }

    private sealed class Browser(string timeZone) : IJSRuntime
    {
        public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args)
        {
            object result = identifier == "getTimeZone" ? timeZone : Array.Empty<string>();
            return ValueTask.FromResult((T)result);
        }
        public ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken ct, object?[]? args) =>
            InvokeAsync<T>(identifier, args);
    }

    /// <summary>Local storage where every read returns one value or throws one error</summary>
    public class FakeStorage : DispatchProxy
    {
        private string? _value;
        private Exception? _error;

        public static ILocalStorageService Returning(string? value) => Create(value, null);
        public static ILocalStorageService Throwing(Exception error) => Create(null, error);

        private static ILocalStorageService Create(string? value, Exception? error)
        {
            var storage = Create<ILocalStorageService, FakeStorage>();
            var fake = (FakeStorage)(object)storage;
            fake._value = value;
            fake._error = error;
            return storage;
        }

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            if (_error != null) throw _error;
            if (method!.ReturnType == typeof(ValueTask<string>)) return ValueTask.FromResult(_value!);
            return method.ReturnType.IsValueType ? Activator.CreateInstance(method.ReturnType) : null;
        }
    }
}
