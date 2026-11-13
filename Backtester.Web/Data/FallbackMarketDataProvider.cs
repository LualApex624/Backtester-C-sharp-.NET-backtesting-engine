using Backtester.Web.Domain;

namespace Backtester.Web.Data;

/// <summary>Tries the primary source; if it fails, tries the fallback source.</summary>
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
                    $"{primaryError.Message} — CSV fallback: {secondaryError.Message}", primaryError);
            }
        }
    }
}
