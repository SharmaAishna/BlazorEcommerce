using System.Security.Claims;
using System.Text.Json;

namespace BlazorEcommerce_Client.Helper
{
    public static class JwtParser
    {
        public static IEnumerable<Claim> ParseClaimsFromJwt(string jwt)
        {
            var claims = new List<Claim>();
            var payload = jwt.Split('.')[1];

            var jsonBytes = ParseBase64WithoutPadding(payload);

            var keyValuePairs = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonBytes) ?? [];
            claims.AddRange(keyValuePairs.Select(kvp => new Claim(kvp.Key, kvp.Value?.ToString() ?? string.Empty)));
            return claims;
        }
        public static bool IsExpired(string jwt)
        {
            var expiry = ParseClaimsFromJwt(jwt).FirstOrDefault(c => c.Type == "exp")?.Value;
            return long.TryParse(expiry, out var seconds) && DateTimeOffset.FromUnixTimeSeconds(seconds) <= DateTimeOffset.UtcNow;
        }
        private static byte[] ParseBase64WithoutPadding(string base64)
        {
            //tokens use the web-safe alphabet
            base64 = base64.Replace('-', '+').Replace('_', '/');
            switch (base64.Length % 4)
            {
                case 2: base64 += "=="; break;
                case 3: base64 += "="; break;
            }
            return Convert.FromBase64String(base64);
        }
    }
}
