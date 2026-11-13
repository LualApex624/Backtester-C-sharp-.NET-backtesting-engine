using System.Globalization;
using System.Text;
using Backtester.Web.Domain;

namespace Backtester.Web.Data;

/// <summary>
/// Cache local en fichiers CSV (un fichier par symbole et par fréquence, ex. « AAPL_daily.csv »).
/// Si le fichier est assez récent, l'API n'est pas appelée ; si l'API échoue et qu'un fichier plus ancien existe,
/// on s'en sert plutôt que de bloquer l'utilisateur.
/// </summary>
public sealed class CachedMarketDataProvider : IMarketDataProvider
{
    private readonly IMarketDataProvider _inner;
    private readonly string _folder;
    private readonly TimeSpan _maxAge;
    private readonly Func<DateTime> _utcNow;

    public CachedMarketDataProvider(
        IMarketDataProvider inner,
        string folder,
        TimeSpan? maxAge = null,
        Func<DateTime>? utcNow = null)
    {
        _inner = inner;
        _folder = folder;
        _maxAge = maxAge ?? TimeSpan.FromHours(12);
        _utcNow = utcNow ?? (() => DateTime.UtcNow);
    }

    public async Task<PriceSeries> GetSeriesAsync(string symbol, Timeframe timeframe, CancellationToken cancellationToken = default)
    {
        var path = PathFor(symbol, timeframe);
        var cacheExists = File.Exists(path);

        if (cacheExists && _utcNow() - File.GetLastWriteTimeUtc(path) <= _maxAge)
        {
            return CsvPriceParser.ParseFile(symbol, timeframe, path);
        }

        try
        {
            var series = await _inner.GetSeriesAsync(symbol, timeframe, cancellationToken);
            Save(series, path);
            return series;
        }
        catch (MarketDataException) when (cacheExists)
        {
            return CsvPriceParser.ParseFile(symbol, timeframe, path);
        }
    }

    public string PathFor(string symbol, Timeframe timeframe)
    {
        var safe = new string(symbol.Trim().ToUpperInvariant()
            .Select(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '_' ? c : '_')
            .ToArray());
        return Path.Combine(_folder, $"{safe}_{timeframe.ToString().ToLowerInvariant()}.csv");
    }

    private void Save(PriceSeries series, string path)
    {
        Directory.CreateDirectory(_folder);

        var text = new StringBuilder("date,open,high,low,close,volume\n");
        foreach (var bar in series.Bars)
        {
            text.Append(bar.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(',')
                .Append(bar.Open.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(bar.High.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(bar.Low.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(bar.Close.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(bar.Volume.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }

        // Écriture dans un fichier temporaire puis remplacement : pas de fichier à moitié écrit.
        var temp = path + ".tmp";
        File.WriteAllText(temp, text.ToString());
        File.Move(temp, path, overwrite: true);
    }
}
