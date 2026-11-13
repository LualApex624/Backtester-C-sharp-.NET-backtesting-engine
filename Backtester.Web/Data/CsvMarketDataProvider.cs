using Backtester.Web.Domain;

namespace Backtester.Web.Data;

/// <summary>
/// Fallback source: a folder of CSV files. We look for "AAPL_daily.csv" (or "AAPL_weekly.csv");
/// for daily data, "AAPL.csv" is also accepted.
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
                ?? throw new MarketDataException($"CSV file not found: {candidates[0]}");

            return Task.FromResult(CsvPriceParser.ParseFile(symbol, timeframe, path));
        }
        catch (MarketDataException ex)
        {
            return Task.FromException<PriceSeries>(ex);
        }
    }
}
