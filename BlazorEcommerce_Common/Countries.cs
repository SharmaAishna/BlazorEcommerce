namespace BlazorEcommerce_Common
{
    /// <summary>A country the shop supports: its phone dialling code and its currency.</summary>
    public sealed record Country(string Code, string Name, string DialCode, string Currency);

    /// <summary>
    /// Countries the shop knows, so the visitor's location can choose both the currency
    /// and the phone dialling code on the sign-up page.
    /// </summary>
    public static class Countries
    {
        public static readonly IReadOnlyList<Country> All = new List<Country>
        {
            new("GB", "United Kingdom", "+44", "GBP"),
            new("US", "United States", "+1", "USD"),
            new("CA", "Canada", "+1", "CAD"),
            new("AU", "Australia", "+61", "AUD"),
            new("CH", "Switzerland", "+41", "CHF"),
            new("SE", "Sweden", "+46", "SEK"),
            new("NO", "Norway", "+47", "NOK"),
            new("DK", "Denmark", "+45", "DKK"),
            new("PL", "Poland", "+48", "PLN"),
            new("IN", "India", "+91", "INR"),
            new("AT", "Austria", "+43", "EUR"),
            new("BE", "Belgium", "+32", "EUR"),
            new("BG", "Bulgaria", "+359", "EUR"),
            new("CY", "Cyprus", "+357", "EUR"),
            new("DE", "Germany", "+49", "EUR"),
            new("EE", "Estonia", "+372", "EUR"),
            new("ES", "Spain", "+34", "EUR"),
            new("FI", "Finland", "+358", "EUR"),
            new("FR", "France", "+33", "EUR"),
            new("GR", "Greece", "+30", "EUR"),
            new("HR", "Croatia", "+385", "EUR"),
            new("IE", "Ireland", "+353", "EUR"),
            new("IT", "Italy", "+39", "EUR"),
            new("LT", "Lithuania", "+370", "EUR"),
            new("LU", "Luxembourg", "+352", "EUR"),
            new("LV", "Latvia", "+371", "EUR"),
            new("MT", "Malta", "+356", "EUR"),
            new("NL", "Netherlands", "+31", "EUR"),
            new("PT", "Portugal", "+351", "EUR"),
            new("SI", "Slovenia", "+386", "EUR"),
            new("SK", "Slovakia", "+421", "EUR"),
        };

        private static readonly Dictionary<string, Country> ByCode =
            All.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);

        /// <summary>The country shown for a currency when the visitor's own country uses another one.</summary>
        private static readonly Dictionary<string, string> DefaultForCurrency = new(StringComparer.OrdinalIgnoreCase)
        {
            ["GBP"] = "GB", ["USD"] = "US", ["CAD"] = "CA", ["AUD"] = "AU", ["CHF"] = "CH", ["SEK"] = "SE",
            ["NOK"] = "NO", ["DKK"] = "DK", ["PLN"] = "PL", ["INR"] = "IN", ["EUR"] = "DE",
        };

        /// <summary>Time zones that name a single supported country, such as Europe/Amsterdam.</summary>
        private static readonly Dictionary<string, string> TimeZoneCountries = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Europe/London"] = "GB", ["Europe/Belfast"] = "GB", ["Europe/Dublin"] = "IE",
            ["Europe/Amsterdam"] = "NL", ["Europe/Brussels"] = "BE", ["Europe/Berlin"] = "DE", ["Europe/Busingen"] = "DE",
            ["Europe/Paris"] = "FR", ["Europe/Madrid"] = "ES", ["Atlantic/Canary"] = "ES", ["Africa/Ceuta"] = "ES",
            ["Europe/Rome"] = "IT", ["Europe/Vienna"] = "AT", ["Europe/Lisbon"] = "PT", ["Atlantic/Madeira"] = "PT",
            ["Atlantic/Azores"] = "PT", ["Europe/Helsinki"] = "FI", ["Europe/Athens"] = "GR", ["Europe/Zagreb"] = "HR",
            ["Europe/Vilnius"] = "LT", ["Europe/Riga"] = "LV", ["Europe/Tallinn"] = "EE", ["Europe/Luxembourg"] = "LU",
            ["Europe/Malta"] = "MT", ["Europe/Ljubljana"] = "SI", ["Europe/Bratislava"] = "SK", ["Europe/Sofia"] = "BG",
            ["Asia/Nicosia"] = "CY", ["Asia/Famagusta"] = "CY", ["Europe/Zurich"] = "CH", ["Europe/Stockholm"] = "SE",
            ["Europe/Oslo"] = "NO", ["Europe/Copenhagen"] = "DK", ["Europe/Warsaw"] = "PL",
            ["Asia/Kolkata"] = "IN", ["Asia/Calcutta"] = "IN",
            ["America/New_York"] = "US", ["America/Chicago"] = "US", ["America/Denver"] = "US",
            ["America/Los_Angeles"] = "US", ["America/Phoenix"] = "US", ["America/Anchorage"] = "US",
            ["America/Detroit"] = "US", ["America/Boise"] = "US", ["America/Juneau"] = "US", ["America/Adak"] = "US",
            ["Pacific/Honolulu"] = "US",
            ["America/Toronto"] = "CA", ["America/Vancouver"] = "CA", ["America/Montreal"] = "CA",
            ["America/Edmonton"] = "CA", ["America/Winnipeg"] = "CA", ["America/Halifax"] = "CA",
            ["America/St_Johns"] = "CA", ["America/Regina"] = "CA", ["America/Moncton"] = "CA",
            ["America/Whitehorse"] = "CA",
        };

        /// <summary>The supported country with this two-letter code, or null.</summary>
        public static Country? Find(string? code) =>
            code != null && ByCode.TryGetValue(code.Trim(), out var country) ? country : null;

        /// <summary>The country for an IANA time zone such as "Europe/Amsterdam", or null when it is not clear.</summary>
        public static Country? ForTimeZone(string? timeZone)
        {
            if (string.IsNullOrWhiteSpace(timeZone))
            {
                return null;
            }
            if (TimeZoneCountries.TryGetValue(timeZone.Trim(), out var code))
            {
                return Find(code);
            }
            return timeZone.StartsWith("Australia/", StringComparison.OrdinalIgnoreCase) ? Find("AU") : null;
        }

        /// <summary>The first supported country named by the browser's languages, such as "nl-NL", or null.</summary>
        public static Country? ForLanguages(IEnumerable<string>? languageTags)
        {
            foreach (var tag in languageTags ?? Enumerable.Empty<string>())
            {
                // The country is the last two-letter part: "en-GB", "sr-Latn-RS"
                var region = tag.Split('-', '_').Skip(1).LastOrDefault(p => p.Length == 2);
                var country = Find(region);
                if (country != null)
                {
                    return country;
                }
            }
            return null;
        }

        /// <summary>
        /// Where the visitor is: the time zone first, because it follows the computer's location,
        /// then the browser's languages, otherwise the United Kingdom.
        /// </summary>
        public static Country Detect(string? timeZone, IEnumerable<string>? languageTags) =>
            ForTimeZone(timeZone) ?? ForLanguages(languageTags) ?? Find("GB")!;

        /// <summary>
        /// The country to show with a chosen currency: the visitor's own country when it uses that
        /// currency (a Dutch visitor paying in euros stays +31), otherwise the currency's main country.
        /// </summary>
        public static Country ForCurrency(string currency, Country? home)
        {
            if (home != null && string.Equals(home.Currency, currency, StringComparison.OrdinalIgnoreCase))
            {
                return home;
            }
            return DefaultForCurrency.TryGetValue(currency, out var code) ? Find(code)! : Find("GB")!;
        }

        /// <summary>
        /// A phone number in international form, such as "+31 612345678". A number that already
        /// starts with + is kept as typed; a leading 0 of a national number is dropped.
        /// </summary>
        public static string WithDialCode(string? phoneNumber, Country country)
        {
            var number = (phoneNumber ?? "").Trim();
            if (number.Length == 0 || number.StartsWith('+'))
            {
                return number;
            }
            return $"{country.DialCode} {number.TrimStart('0')}";
        }
    }
}
