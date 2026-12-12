using BlazorEcommerce_Common;
using System.Globalization;

namespace BlazorEcommerce.Tests;

public class CurrenciesTests
{
    [Theory]
    [InlineData(new[] { "nl-NL", "en" }, "EUR")]
    [InlineData(new[] { "en-GB" }, "GBP")]
    [InlineData(new[] { "en-US" }, "USD")]
    [InlineData(new[] { "de-CH" }, "CHF")]
    [InlineData(new[] { "sr-Latn-RS", "fr-FR" }, "EUR")] // first language with a supported country
    [InlineData(new[] { "en", "nl" }, "GBP")]            // no country given
    [InlineData(new[] { "ja-JP" }, "GBP")]               // country without a supported currency
    [InlineData(new string[0], "GBP")]
    public void ForLanguages_PicksTheCurrencyOfTheBrowsersCountry(string[] languages, string expected)
    {
        Assert.Equal(expected, Currencies.ForLanguages(languages));
    }

    [Theory]
    [InlineData("eur", "EUR")]
    [InlineData(" USD ", "USD")]
    [InlineData("JPY", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Normalize_AcceptsOnlySupportedCurrencies(string? input, string? expected)
    {
        Assert.Equal(expected, Currencies.Normalize(input));
    }

    [Theory]
    [InlineData(5, 1.1975, 5.99)]    // 5.9875 rounds up
    [InlineData(10, 1.2957, 12.96)]
    [InlineData(5, 1, 5)]
    [InlineData(0.125, 1, 0.13)]     // half a cent rounds away from zero
    public void Convert_RoundsToCents(double price, double rate, double expected)
    {
        Assert.Equal(expected, Currencies.Convert(price, rate));
    }

    [Theory]
    [InlineData(5.99, 599)]
    [InlineData(0.29, 29)]           // 0.29 * 100 is 28.999... in floating point
    [InlineData(12.96, 1296)]
    public void ToMinorUnits_GivesExactCents(double amount, long expected)
    {
        Assert.Equal(expected, Currencies.ToMinorUnits(amount));
    }

    [Fact]
    public void Format_UsesTheCurrencySymbolWithTheLocalNumberStyle()
    {
        Assert.Equal("€5.99", Currencies.Format(5.99, "EUR", CultureInfo.GetCultureInfo("en-GB")));
        Assert.Equal("£5.00", Currencies.Format(5, "GBP", CultureInfo.GetCultureInfo("en-GB")));
        // A Dutch browser writes a decimal comma, but a GBP price keeps the pound sign
        Assert.Contains("£", Currencies.Format(5, "GBP", CultureInfo.GetCultureInfo("nl-NL")));
        Assert.Contains("5,00", Currencies.Format(5, "GBP", CultureInfo.GetCultureInfo("nl-NL")));
    }
}
