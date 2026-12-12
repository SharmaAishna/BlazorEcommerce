using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using BlazorEcommerce_Common;
using Xunit;

namespace BlazorEcommerce.Tests
{
    public class AiBotsTests
    {
        [Theory]
        [InlineData("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko; compatible; GPTBot/1.2; +https://openai.com/gptbot)")]
        [InlineData("Mozilla/5.0 (compatible; ClaudeBot/1.0; +claudebot@anthropic.com)")]
        [InlineData("Mozilla/5.0 (compatible; Claude-User/1.0)")]
        [InlineData("Mozilla/5.0 (compatible; PerplexityBot/1.0)")]
        [InlineData("CCBot/2.0 (https://commoncrawl.org/faq/)")]
        public void Announced_ai_bots_are_refused(string userAgent)
        {
            Assert.True(AiBots.IsAiBot(userAgent));
        }

        [Theory]
        [InlineData("Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36")]
        [InlineData("Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)")]
        [InlineData("Stripe/1.0 (+https://stripe.com/docs/webhooks)")]
        [InlineData("")]
        [InlineData(null)]
        public void Browsers_search_engines_and_stripe_are_let_in(string? userAgent)
        {
            Assert.False(AiBots.IsAiBot(userAgent));
        }

        [Fact]
        public void Robots_txt_keeps_ai_bots_out_and_search_engines_in()
        {
            Assert.Contains("User-agent: GPTBot\nDisallow: /", AiBots.RobotsTxt);
            Assert.EndsWith("User-agent: *\nDisallow: /api/\nAllow: /\n", AiBots.RobotsTxt);
        }

        [Fact]
        public void Shop_robots_txt_and_block_rule_match_the_list()
        {
            var client = Path.Combine(RepoRoot(), "BlazorEcommerce_Client");

            Assert.Equal(AiBots.RobotsTxt, File.ReadAllText(Path.Combine(client, "wwwroot", "robots.txt")));
            var config = File.ReadAllText(Path.Combine(client, "hosting.web.config"));
            var pattern = Regex.Match(config, "HTTP_USER_AGENT}\" pattern=\"([^\"]+)\"").Groups[1].Value;
            Assert.Equal(AiBots.Pattern, pattern);
        }

        private static string RepoRoot([CallerFilePath] string path = "") =>
            Path.GetDirectoryName(Path.GetDirectoryName(path))!;
    }
}
