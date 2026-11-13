using Backtester.Web.Domain;

namespace Backtester.Web.Data;

/// <summary>
/// Source de secours : un dossier de fichiers CSV. On cherche « AAPL_daily.csv » (ou « AAPL_weekly.csv ») ;
/// pour le journalier, « AAPL.csv » est aussi accepté.
/// </summary>
public sealed class CsvMarketDataProvider : IMarketDataProvider
{
    private readonly string _folder;

    public CsvMarketDataProvider(string folder)
    {
        _folder = folder;
    }

    public Task<PriceSeries> GetSeriesAsync(string symbol, Timeframe timeframe, CancellationToken cancellationToken = default)
    {
        try
        {
            var name = symbol.Trim().ToUpperInvariant();
            var candidates = new List<string> { Path.Combine(_folder, $"{name}_{timeframe.ToString().ToLowerInvariant()}.csv") };
            if (timeframe == Timeframe.Daily)
            {
                candidates.Add(Path.Combine(_folder, $"{name}.csv"));
            }

            var path = candidates.FirstOrDefault(File.Exists)
                ?? throw new MarketDataException($"Fichier CSV introuvable : {candidates[0]}");

            return Task.FromResult(CsvPriceParser.ParseFile(symbol, timeframe, path));
        }
        catch (MarketDataException ex)
        {
            return Task.FromException<PriceSeries>(ex);
        }
    }
}
