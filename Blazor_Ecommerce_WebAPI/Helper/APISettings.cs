namespace Blazor_Ecommerce_WebAPI.Helper
{
    public class APISettings
    {
        public string SecretKey { get; set; } = null!;
        public string ValidAudience { get; set; } = null!;
        public string ValidIssuer { get; set; } = null!;
    }
}
