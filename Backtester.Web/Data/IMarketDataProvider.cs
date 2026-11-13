using Backtester.Web.Domain;

namespace Backtester.Web.Data;

/// <summary>Une source de prix historiques (API, fichier, cache...).</summary>
public interface IMarketDataProvider
{
    Task<PriceSeries> GetSeriesAsync(string symbol, Timeframe timeframe, CancellationToken cancellationToken = default);
}

/// <summary>Erreur lisible renvoyée quand les données sont introuvables, invalides ou refusées par l'API.</summary>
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
