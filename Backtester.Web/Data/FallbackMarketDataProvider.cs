using Backtester.Web.Domain;

namespace Backtester.Web.Data;

/// <summary>Essaie la source principale ; si elle échoue, essaie la source de secours.</summary>
public sealed class FallbackMarketDataProvider : IMarketDataProvider
{
    private readonly IMarketDataProvider _primary;
    private readonly IMarketDataProvider _secondary;

    public FallbackMarketDataProvider(IMarketDataProvider primary, IMarketDataProvider secondary)
    {
        _primary = primary;
        _secondary = secondary;
    }

    public async Task<PriceSeries> GetSeriesAsync(string symbol, Timeframe timeframe, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _primary.GetSeriesAsync(symbol, timeframe, cancellationToken);
        }
        catch (MarketDataException primaryError)
        {
            try
            {
                return await _secondary.GetSeriesAsync(symbol, timeframe, cancellationToken);
            }
            catch (MarketDataException secondaryError)
            {
                throw new MarketDataException(
                    $"{primaryError.Message} — Secours CSV : {secondaryError.Message}", primaryError);
            }
        }
    }
}
