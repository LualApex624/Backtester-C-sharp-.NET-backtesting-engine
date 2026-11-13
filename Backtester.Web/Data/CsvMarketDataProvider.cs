using Backtester.Web.Domain;

namespace Backtester.Web.Data;

/// <summary>Source de secours : un dossier contenant un fichier CSV par symbole (« AAPL.csv »).</summary>
public sealed class CsvMarketDataProvider : IMarketDataProvider
{
    private readonly string _folder;

    public CsvMarketDataProvider(string folder)
    {
        _folder = folder;
    }

    public Task<PriceSeries> GetSeriesAsync(string symbol, Timeframe timeframe, CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(_folder, $"{symbol.Trim().ToUpperInvariant()}.csv");
        if (!File.Exists(path))
        {
            throw new MarketDataException($"Fichier introuvable : {path}");
        }

        return Task.FromResult(CsvPriceParser.ParseFile(symbol, timeframe, path));
    }
}
