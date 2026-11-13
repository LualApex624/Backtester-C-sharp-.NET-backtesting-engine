using System.Globalization;
using System.Text.Json;
using Backtester.Web.Domain;

namespace Backtester.Web.Data;

/// <summary>
/// Daily or weekly prices from the Twelve Data API (free tier: 800 calls/day, 8/minute, 5000 points per request).
/// Prices are split-adjusted; dividends are not included ("price" return, to be stated in the report).
/// </summary>
public sealed class TwelveDataProvider : IMarketDataProvider
{
    private const string BaseUrl = "https://api.twelvedata.com/time_series";

    private readonly HttpClient _http;
    private readonly string _apiKey;
    private readonly Func<DateOnly> _today;

    public TwelveDataProvider(HttpClient http, string apiKey, Func<DateOnly>? today = null)
    {
        _http = http;
        _apiKey = apiKey;
        _today = today ?? (() => DateOnly.FromDateTime(DateTime.UtcNow));
    }

    public async Task<PriceSeries> GetSeriesAsync(string symbol, Timeframe timeframe, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            throw new MarketDataException("Twelve Data API key is missing (see README: user-secrets).");
        }

        var url = $"{BaseUrl}?symbol={Uri.EscapeDataString(symbol.Trim())}" +
                  $"&interval={IntervalFor(timeframe)}&outputsize=5000&order=asc&format=JSON" +
                  $"&apikey={Uri.EscapeDataString(_apiKey)}";

        string json;
        try
        {
            using var response = await _http.GetAsync(url, cancellationToken);
            json = await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new MarketDataException("Cannot reach Twelve Data (network connection?).", ex);
        }

        return ParseTimeSeries(symbol, timeframe, json, _today());
    }

    public static string IntervalFor(Timeframe timeframe) => timeframe switch
    {
        Timeframe.Daily => "1day",
        Timeframe.Weekly => "1week",
        _ => throw new ArgumentOutOfRangeException(nameof(timeframe))
    };

    /// <summary>Turns the API's JSON response into a price series (public so it can be tested without network access).</summary>
    public static PriceSeries ParseTimeSeries(string symbol, Timeframe timeframe, string json, DateOnly today)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new MarketDataException("Unreadable response from Twelve Data.", ex);
        }

        using (document)
        {
            var root = document.RootElement;

            if (root.TryGetProperty("status", out var status) && status.GetString() == "error")
            {
                var message = root.TryGetProperty("message", out var m) ? m.GetString() : "unknown error";
                throw new MarketDataException($"Twelve Data rejected the request: {message}");
            }

            if (!root.TryGetProperty("values", out var values) || values.ValueKind != JsonValueKind.Array)
            {
                throw new MarketDataException("Twelve Data response has no data (\"values\" is missing).");
            }

            var bars = new List<Bar>();
            foreach (var item in values.EnumerateArray())
            {
                var date = DateOnly.ParseExact(
                    item.GetProperty("datetime").GetString()![..10], "yyyy-MM-dd", CultureInfo.InvariantCulture);
                var volume = item.TryGetProperty("volume", out var v) && v.GetString() is { Length: > 0 } text
                    ? (long)decimal.Parse(text, CultureInfo.InvariantCulture)
                    : 0L;

                bars.Add(new Bar(
                    date,
                    Number(item, "open"),
                    Number(item, "high"),
                    Number(item, "low"),
                    Number(item, "close"),
                    volume));
            }

            // A weekly bar is dated on its Monday: if the week is not over, the bar is incomplete, so we drop it.
            if (timeframe == Timeframe.Weekly)
            {
                bars.RemoveAll(b => b.Date.AddDays(7) > today);
            }

            if (bars.Count == 0)
            {
                throw new MarketDataException($"No data for {symbol}.");
            }

            return new PriceSeries(symbol, timeframe, bars);
        }
    }

    private static decimal Number(JsonElement item, string name) =>
        decimal.Parse(item.GetProperty(name).GetString()!, CultureInfo.InvariantCulture);
}
