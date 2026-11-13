using Backtester.Web.Domain;

namespace Backtester.Web.Data;

/// <summary>A source of historical prices (API, file, cache...).</summary>
public interface IMarketDataProvider
{
    Task<PriceSeries> GetSeriesAsync(string symbol, Timeframe timeframe, CancellationToken cancellationToken = default);
}

/// <summary>Readable error raised when data is missing, invalid or rejected by the API.</summary>
public sealed class MarketDataException : Exception
{
    public MarketDataException(string message)
        : base(message)
    {
    }

    public MarketDataException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
