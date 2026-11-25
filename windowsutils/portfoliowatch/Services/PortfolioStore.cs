using System.Globalization;
using System.IO;
using System.Text;
using PortfolioWatch.Models;

namespace PortfolioWatch.Services;

public sealed class PortfolioStore
{
    private readonly string _path;

    public PortfolioStore()
    {
        Folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PortfolioWatch");
        _path = Path.Combine(Folder, "watchlist.csv");
    }

    public string Folder { get; }

    public string FilePath => _path;

    public IReadOnlyList<SavedTicker> Load(out string? error)
    {
        error = null;
        if (!File.Exists(_path))
            return [];

        try
        {
            string[] lines = File.ReadAllLines(_path);
            var map = new Dictionary<string, SavedTicker>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith('#') || line.StartsWith("Symbol", StringComparison.OrdinalIgnoreCase))
                    continue;

                string[] parts = line.Split(',');
                string symbol = SymbolRules.Normalize(parts[0]);
                if (!SymbolRules.IsValid(symbol))
                    continue;

                bool enabled = parts.Length > 1 && IsTrue(parts[1]);
                decimal? price = null;
                if (parts.Length > 2
                    && decimal.TryParse(parts[2].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed)
                    && parsed > 0)
                {
                    price = parsed;
                }

                bool latched = parts.Length > 3 && IsTrue(parts[3]);
                if (!enabled || price is null)
                {
                    enabled = false;
                    price = null;
                    latched = false;
                }

                map[symbol] = new SavedTicker(symbol, enabled, price, latched);
            }

            return map.Values.ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            error = "Couldn't read the watchlist file.";
            return [];
        }
    }

    public void Save(IEnumerable<SavedTicker> items)
    {
        Directory.CreateDirectory(Folder);
        var builder = new StringBuilder();
        builder.AppendLine("Symbol,AlertEnabled,AlertPrice,AlertLatched");
        foreach (SavedTicker item in items)
        {
            builder.Append(item.Symbol);
            builder.Append(',');
            builder.Append(item.AlertEnabled ? "true" : "false");
            builder.Append(',');
            builder.Append(item.AlertPrice?.ToString("0.########", CultureInfo.InvariantCulture) ?? "");
            builder.Append(',');
            builder.Append(item.AlertLatched ? "true" : "false");
            builder.AppendLine();
        }

        string temporary = _path + ".tmp";
        File.WriteAllText(temporary, builder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        File.Move(temporary, _path, overwrite: true);
    }

    private static bool IsTrue(string value)
    {
        string text = value.Trim();
        return text.Equals("true", StringComparison.OrdinalIgnoreCase)
            || text.Equals("yes", StringComparison.OrdinalIgnoreCase)
            || text == "1";
    }
}
