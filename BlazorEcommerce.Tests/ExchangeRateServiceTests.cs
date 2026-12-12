using Blazor_Ecommerce_WebAPI.Helper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net;
using System.Text;

namespace BlazorEcommerce.Tests;

public class ExchangeRateServiceTests
{
    private const string Rates = """{"amount":1.0,"base":"GBP","date":"2026-12-11","rates":{"EUR":1.1975,"USD":1.2957,"JPY":190.1}}""";

    private sealed class FakeHandler : HttpMessageHandler
    {
        public Func<HttpResponseMessage> Respond { get; set; } = () => new HttpResponseMessage(HttpStatusCode.OK);
        public int Calls { get; private set; }
        public Uri? LastUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            LastUri = request.RequestUri;
            return Task.FromResult(Respond());
        }
    }

    private sealed class FakeFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class FakeTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 12, 9, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static HttpResponseMessage Json(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static ExchangeRateService Create(FakeHandler handler, FakeTime time) =>
        new(new FakeFactory(handler), new ConfigurationBuilder().Build(), NullLogger<ExchangeRateService>.Instance, time);

    [Fact]
    public async Task GetRates_KeepsOnlySupportedCurrenciesAndAddsTheBase()
    {
        var handler = new FakeHandler { Respond = () => Json(Rates) };

        var rates = await Create(handler, new FakeTime()).GetRates();

        Assert.Equal(1, rates.Rates["GBP"]);
        Assert.Equal(1.1975, rates.Rates["EUR"]);
        Assert.False(rates.Rates.ContainsKey("JPY"));
        Assert.Equal("2026-12-11", rates.Date);
        Assert.Contains("base=GBP", handler.LastUri!.Query);
    }

    [Fact]
    public async Task GetRates_UsesTheSavedRatesForSixHours()
    {
        var handler = new FakeHandler { Respond = () => Json(Rates) };
        var time = new FakeTime();
        var service = Create(handler, time);

        await service.GetRates();
        time.Now = time.Now.AddHours(5);
        await service.GetRates();
        Assert.Equal(1, handler.Calls);

        time.Now = time.Now.AddHours(2);
        await service.GetRates();
        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task GetRates_KeepsTheLastRatesWhenTheServiceIsDown()
    {
        var handler = new FakeHandler { Respond = () => Json(Rates) };
        var time = new FakeTime();
        var service = Create(handler, time);
        await service.GetRates();

        handler.Respond = () => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        time.Now = time.Now.AddDays(1);

        Assert.Equal(1.1975, await service.GetRate("EUR"));
    }

    [Fact]
    public async Task GetRates_FallsBackToPoundsOnlyWithoutAnyRates()
    {
        var handler = new FakeHandler { Respond = () => Json("not json") };

        var service = Create(handler, new FakeTime());

        Assert.Equal(1, await service.GetRate("GBP"));
        Assert.Null(await service.GetRate("EUR"));
    }
}
