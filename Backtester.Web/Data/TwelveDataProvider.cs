using System.Globalization;
using System.Text.Json;
using Backtester.Web.Domain;

namespace Backtester.Web.Data;

/// <summary>
/// Prix journaliers ou hebdomadaires via l'API Twelve Data (offre gratuite : 800 appels/jour, 8/minute, 5000 points par requête).
/// Les prix sont ajustés des splits ; les dividendes ne sont pas inclus (rendement « prix », à signaler dans le rapport).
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
            throw new MarketDataException("Clé API Twelve Data manquante (voir README : user-secrets).");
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
            throw new MarketDataException("Impossible de joindre Twelve Data (connexion ?).", ex);
        }

        return ParseTimeSeries(symbol, timeframe, json, _today());
    }

    public static string IntervalFor(Timeframe timeframe) => timeframe switch
    {
        Timeframe.Daily => "1day",
        Timeframe.Weekly => "1week",
        _ => throw new ArgumentOutOfRangeException(nameof(timeframe))
    };

    /// <summary>Transforme la réponse JSON de l'API en série de prix (public pour être testé sans réseau).</summary>
    public static PriceSeries ParseTimeSeries(string symbol, Timeframe timeframe, string json, DateOnly today)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new MarketDataException("Réponse illisible de Twelve Data.", ex);
        }

        using (document)
        {
            var root = document.RootElement;

            if (root.TryGetProperty("status", out var status) && status.GetString() == "error")
            {
                var message = root.TryGetProperty("message", out var m) ? m.GetString() : "erreur inconnue";
                throw new MarketDataException($"Twelve Data a refusé la requête : {message}");
            }

            if (!root.TryGetProperty("values", out var values) || values.ValueKind != JsonValueKind.Array)
            {
                throw new MarketDataException("Réponse de Twelve Data sans données (« values » absent).");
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

            // Une barre hebdomadaire est datée du lundi : si la semaine n'est pas terminée, elle est incomplète, on l'écarte.
            if (timeframe == Timeframe.Weekly)
            {
                bars.RemoveAll(b => b.Date.AddDays(7) > today);
            }

            if (bars.Count == 0)
            {
                throw new MarketDataException($"Aucune donnée pour {symbol}.");
            }

            return new PriceSeries(symbol, timeframe, bars);
        }
    }

    private static decimal Number(JsonElement item, string name) =>
        decimal.Parse(item.GetProperty(name).GetString()!, CultureInfo.InvariantCulture);
}
