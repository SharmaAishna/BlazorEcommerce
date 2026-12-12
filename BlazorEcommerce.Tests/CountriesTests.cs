using BlazorEcommerce_Common;
using Xunit;

namespace BlazorEcommerce.Tests
{
    public class CountriesTests
    {
        [Theory]
        [InlineData("Europe/Amsterdam", "NL", "+31", "EUR")]
        [InlineData("Europe/London", "GB", "+44", "GBP")]
        [InlineData("America/Toronto", "CA", "+1", "CAD")]
        [InlineData("America/New_York", "US", "+1", "USD")]
        [InlineData("Australia/Sydney", "AU", "+61", "AUD")]
        [InlineData("Asia/Kolkata", "IN", "+91", "INR")]
        public void Time_zone_picks_country_dial_code_and_currency(string zone, string code, string dial, string currency)
        {
            var country = Countries.ForTimeZone(zone);

            Assert.NotNull(country);
            Assert.Equal(code, country!.Code);
            Assert.Equal(dial, country.DialCode);
            Assert.Equal(currency, country.Currency);
        }

        [Fact]
        public void Time_zone_wins_over_browser_language()
        {
            // An English-language browser on a computer in the Netherlands
            var country = Countries.Detect("Europe/Amsterdam", new[] { "en-US", "en" });

            Assert.Equal("NL", country.Code);
        }

        [Fact]
        public void Unknown_time_zone_falls_back_to_browser_language_then_UK()
        {
            Assert.Equal("DE", Countries.Detect("Asia/Tokyo", new[] { "de-DE" }).Code);
            Assert.Equal("GB", Countries.Detect(null, new[] { "ja" }).Code);
        }

        [Fact]
        public void Chosen_currency_keeps_home_country_when_it_uses_that_currency()
        {
            var netherlands = Countries.Find("NL");

            Assert.Equal("+31", Countries.ForCurrency("EUR", netherlands).DialCode);
        }

        [Theory]
        [InlineData("USD", "+1")]
        [InlineData("GBP", "+44")]
        [InlineData("INR", "+91")]
        [InlineData("EUR", "+49")]
        public void Chosen_foreign_currency_switches_to_its_main_country(string currency, string dial)
        {
            var netherlands = Countries.Find("NL");
            var britain = Countries.Find("GB");
            var home = currency == "EUR" ? britain : netherlands;

            Assert.Equal(dial, Countries.ForCurrency(currency, home).DialCode);
        }

        [Theory]
        [InlineData("0612345678", "+31 612345678")]
        [InlineData("612345678", "+31 612345678")]
        [InlineData("+44 7700 900123", "+44 7700 900123")]
        [InlineData("  ", "")]
        public void Phone_number_gets_dial_code_once(string typed, string expected)
        {
            Assert.Equal(expected, Countries.WithDialCode(typed, Countries.Find("NL")!));
        }
    }
}
