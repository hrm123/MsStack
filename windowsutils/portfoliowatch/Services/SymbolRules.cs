using System.Text.RegularExpressions;

namespace PortfolioWatch.Services;

public static class SymbolRules
{
    public const int MaxTickers = 40;

    private static readonly Regex Pattern = new(
        @"^[\^A-Z0-9][A-Z0-9.\-=]{0,19}$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static string Normalize(string text) => text.Trim().ToUpperInvariant();

    public static bool IsValid(string symbol) => Pattern.IsMatch(symbol);
}
