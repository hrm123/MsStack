using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace PortfolioWatch.Services;

public enum QuoteError
{
    None,
    NotFound,
    RateLimited,
    Unavailable
}

public sealed record QuoteSnapshot(decimal Price, double ChangePercent, string? ShortName, string? Currency);

public readonly record struct QuoteResult(QuoteSnapshot? Quote, QuoteError Error);

/// <summary>
/// Reads the latest regular-session price from Yahoo Finance's chart endpoint.
/// No API key is required. Prints are often delayed, and the day change is
/// versus the previous session close.
/// </summary>
public sealed class QuoteService : IDisposable
{
    private const string UserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36";

    private static readonly string[] Hosts =
    [
        "query1.finance.yahoo.com",
        "query2.finance.yahoo.com"
    ];

    private readonly HttpClient _http = new(new SocketsHttpHandler
    {
        AutomaticDecompression = DecompressionMethods.All,
        PooledConnectionLifetime = TimeSpan.FromMinutes(10)
    })
    {
        Timeout = TimeSpan.FromSeconds(12)
    };

    public QuoteService()
    {
        _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", UserAgent);
        _http.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/json");
    }

    public async Task<IReadOnlyDictionary<string, QuoteResult>> GetQuotesAsync(
        IReadOnlyCollection<string> symbols,
        CancellationToken cancellationToken)
    {
        string[] distinct = symbols.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var output = new Dictionary<string, QuoteResult>(StringComparer.OrdinalIgnoreCase);
        using var gate = new SemaphoreSlim(4);

        Task[] tasks = distinct.Select(async symbol =>
        {
            await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                QuoteResult result = await GetQuoteAsync(symbol, cancellationToken).ConfigureAwait(false);
                lock (output)
                    output[symbol] = result;
            }
            finally
            {
                gate.Release();
            }
        }).ToArray();

        await Task.WhenAll(tasks).ConfigureAwait(false);
        return output;
    }

    public void Dispose() => _http.Dispose();

    private async Task<QuoteResult> GetQuoteAsync(string symbol, CancellationToken cancellationToken)
    {
        QuoteError lastError = QuoteError.Unavailable;
        foreach (string host in Hosts)
        {
            string url =
                $"https://{host}/v8/finance/chart/{Uri.EscapeDataString(symbol)}?range=1d&interval=1d";
            try
            {
                using var response = await _http.GetAsync(url, cancellationToken).ConfigureAwait(false);
                if (response.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    lastError = QuoteError.RateLimited;
                    continue;
                }

                if (response.StatusCode == HttpStatusCode.NotFound)
                    return new QuoteResult(null, QuoteError.NotFound);

                if (!response.IsSuccessStatusCode)
                {
                    lastError = QuoteError.Unavailable;
                    continue;
                }

                await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
                QuoteSnapshot? snapshot = Parse(document.RootElement);
                if (snapshot is null)
                    return new QuoteResult(null, QuoteError.NotFound);

                return new QuoteResult(snapshot, QuoteError.None);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                lastError = QuoteError.Unavailable;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                lastError = QuoteError.Unavailable;
            }
        }

        return new QuoteResult(null, lastError);
    }

    private static QuoteSnapshot? Parse(JsonElement root)
    {
        if (!root.TryGetProperty("chart", out JsonElement chart))
            return null;
        if (!chart.TryGetProperty("result", out JsonElement result)
            || result.ValueKind != JsonValueKind.Array
            || result.GetArrayLength() == 0)
            return null;

        JsonElement meta = result[0].GetProperty("meta");
        if (!TryGetDecimal(meta, "regularMarketPrice", out decimal price))
            return null;

        double change = 0;
        if ((TryGetDecimal(meta, "chartPreviousClose", out decimal previous) || TryGetDecimal(meta, "previousClose", out previous))
            && previous != 0)
        {
            change = (double)((price - previous) / previous * 100m);
        }
        else if (meta.TryGetProperty("regularMarketChangePercent", out JsonElement percentElement)
            && percentElement.TryGetDouble(out double reported))
        {
            change = reported;
        }

        string? name = ReadString(meta, "longName") ?? ReadString(meta, "shortName");
        string? currency = ReadString(meta, "currency");
        return new QuoteSnapshot(price, change, name, currency);
    }

    private static string? ReadString(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out JsonElement value) || value.ValueKind != JsonValueKind.String)
            return null;
        return value.GetString();
    }

    private static bool TryGetDecimal(JsonElement element, string name, out decimal value)
    {
        value = 0;
        if (!element.TryGetProperty(name, out JsonElement property))
            return false;
        if (property.ValueKind != JsonValueKind.Number)
            return false;
        if (property.TryGetDecimal(out value))
            return true;
        if (property.TryGetDouble(out double number) && double.IsFinite(number))
        {
            value = (decimal)number;
            return true;
        }

        return false;
    }
}
