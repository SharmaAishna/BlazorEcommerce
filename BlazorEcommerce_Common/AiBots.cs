namespace BlazorEcommerce_Common
{
    /// <summary>
    /// AI crawlers and AI assistants that announce themselves in their User-Agent.
    /// The apps refuse them, and robots.txt asks them to stay away.
    /// A tool that drives an ordinary browser cannot be told apart this way; logins protect the data.
    /// </summary>
    public static class AiBots
    {
        public static readonly IReadOnlyList<string> UserAgents = new[]
        {
            "GPTBot", "ChatGPT-User", "OAI-SearchBot",
            "ClaudeBot", "Claude-User", "Claude-SearchBot", "anthropic-ai", "Claude-Web",
            "PerplexityBot", "Perplexity-User", "Google-Extended", "GoogleOther",
            "CCBot", "Bytespider", "Amazonbot", "Applebot-Extended", "meta-externalagent",
            "FacebookBot", "cohere-ai", "Diffbot", "YouBot", "MistralAI-User", "DuckAssistBot",
            "Timpibot", "ImagesiftBot", "omgili", "PetalBot",
        };

        /// <summary>True when the User-Agent names one of <see cref="UserAgents"/>.</summary>
        public static bool IsAiBot(string? userAgent) =>
            !string.IsNullOrEmpty(userAgent) &&
            UserAgents.Any(bot => userAgent.Contains(bot, StringComparison.OrdinalIgnoreCase));

        /// <summary>robots.txt that keeps AI crawlers out and lets search engines in.</summary>
        public static string RobotsTxt =>
            string.Concat(UserAgents.Select(bot => $"User-agent: {bot}\nDisallow: /\n\n")) +
            "User-agent: *\nDisallow: /api/\nAllow: /\n";

        /// <summary>The same list as one regular expression, for the shop's IIS rewrite rule.</summary>
        public static string Pattern =>
            string.Join("|", UserAgents.Select(System.Text.RegularExpressions.Regex.Escape));
    }
}
