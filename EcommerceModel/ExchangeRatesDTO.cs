namespace EcommerceModel
{
    /// <summary>How many units of each currency one unit of the base currency buys.</summary>
    public class ExchangeRatesDTO
    {
        public string Base { get; set; } = "GBP";
        public string? Date { get; set; }
        public Dictionary<string, double> Rates { get; set; } = new();
    }
}
