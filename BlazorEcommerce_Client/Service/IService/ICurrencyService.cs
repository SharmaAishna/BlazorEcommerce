namespace BlazorEcommerce_Client.Service.IService
{
    /// <summary>
    /// The currency the visitor sees prices in. Prices are stored in GBP and converted
    /// with today's exchange rate from the API.
    /// </summary>
    public interface ICurrencyService
    {
        /// <summary>The visitor's currency, such as EUR</summary>
        string Code { get; }
        /// <summary>
        /// The country used for the phone dialling code: the visitor's own country, or the
        /// main country of the currency they chose when their own country uses another one
        /// </summary>
        BlazorEcommerce_Common.Country Country { get; }
        /// <summary>Currencies the visitor can choose from</summary>
        IReadOnlyList<string> Available { get; }
        /// <summary>Loads the rates and picks the currency. Safe to call from every page.</summary>
        Task InitAsync();
        Task SetCurrency(string code);
        /// <summary>One price, converted and formatted</summary>
        string Format(double basePrice);
        /// <summary>A price times a quantity, rounded the same way Stripe charges it</summary>
        string FormatLine(double basePrice, int count);
        /// <summary>The total of several lines, rounded the same way Stripe charges it</summary>
        string FormatTotal(IEnumerable<(double BasePrice, int Count)> lines);
    }
}
