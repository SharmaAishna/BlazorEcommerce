using System.Globalization;

namespace BlazorEcommerce_Common
{
    /// <summary>
    /// Currencies the shop can show and charge. Prices are stored in <see cref="Base"/>
    /// and converted with a daily exchange rate.
    /// </summary>
    public static class Currencies
    {
        /// <summary>The currency prices are stored in.</summary>
        public const string Base = "GBP";

        /// <summary>Supported currencies and the symbol shown for each. All use two decimals in Stripe.</summary>
        public static readonly IReadOnlyDictionary<string, string> Symbols = new Dictionary<string, string>
        {
            ["GBP"] = "£",
            ["EUR"] = "€",
            ["USD"] = "$",
            ["CAD"] = "CA$",
            ["AUD"] = "A$",
            ["CHF"] = "CHF",
            ["SEK"] = "kr",
            ["NOK"] = "kr",
            ["DKK"] = "kr.",
            ["PLN"] = "zł",
            ["INR"] = "₹",
        };

        private static readonly HashSet<string> EuroRegions = new(StringComparer.OrdinalIgnoreCase)
        {
            "AT", "BE", "BG", "CY", "DE", "EE", "ES", "FI", "FR", "GR", "HR", "IE", "IT",
            "LT", "LU", "LV", "MT", "NL", "PT", "SI", "SK",
        };

        private static readonly Dictionary<string, string> RegionCurrencies = new(StringComparer.OrdinalIgnoreCase)
        {
            ["GB"] = "GBP", ["US"] = "USD", ["CA"] = "CAD", ["AU"] = "AUD", ["CH"] = "CHF",
            ["SE"] = "SEK", ["NO"] = "NOK", ["DK"] = "DKK", ["PL"] = "PLN", ["IN"] = "INR",
        };

        /// <summary>The supported code in upper case, or null when the shop does not support it.</summary>
        public static string? Normalize(string? code)
        {
            var upper = code?.Trim().ToUpperInvariant();
            return upper != null && Symbols.ContainsKey(upper) ? upper : null;
        }

        /// <summary>The currency for a two-letter country code, or null when not supported.</summary>
        public static string? ForRegion(string? region)
        {
            if (string.IsNullOrWhiteSpace(region))
            {
                return null;
            }
            if (EuroRegions.Contains(region))
            {
                return "EUR";
            }
            return RegionCurrencies.TryGetValue(region, out var code) ? code : null;
        }

        /// <summary>
        /// The currency for the browser's preferred languages, such as "nl-NL" or "en-US".
        /// Uses the first language that names a supported country, otherwise <see cref="Base"/>.
        /// </summary>
        public static string ForLanguages(IEnumerable<string>? languageTags)
        {
            foreach (var tag in languageTags ?? Enumerable.Empty<string>())
            {
                var parts = tag.Split('-', '_');
                // The country is the last two-letter part: "en-GB", "sr-Latn-RS"
                var region = parts.Skip(1).LastOrDefault(p => p.Length == 2);
                var code = ForRegion(region);
                if (code != null)
                {
                    return code;
                }
            }
            return Base;
        }

        /// <summary>A price in <see cref="Base"/> converted with <paramref name="rate"/>, rounded to cents.</summary>
        public static double Convert(double basePrice, double rate) =>
            Math.Round(basePrice * rate, 2, MidpointRounding.AwayFromZero);

        /// <summary>An amount in the smallest unit Stripe expects, such as pence or cents.</summary>
        public static long ToMinorUnits(double amount) =>
            (long)Math.Round(amount * 100, MidpointRounding.AwayFromZero);

        /// <summary>
        /// Formats an amount in the given currency, using the number style of <paramref name="culture"/>
        /// (decimal comma, symbol position) but always the right currency symbol.
        /// </summary>
        public static string Format(double amount, string code, CultureInfo? culture = null)
        {
            var format = (NumberFormatInfo)(culture ?? CultureInfo.CurrentCulture).NumberFormat.Clone();
            format.CurrencySymbol = Symbols.TryGetValue(code, out var symbol) ? symbol : code;
            format.CurrencyDecimalDigits = 2;
            return amount.ToString("C", format);
        }
    }
}
