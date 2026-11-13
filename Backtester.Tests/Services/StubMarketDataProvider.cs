using Backtester.Web.Data;
using Backtester.Web.Domain;

namespace Backtester.Tests.Services;

internal sealed class StubMarketDataProvider : IMarketDataProvider
{
    private readonly Dictionary<string, List<Bar>> _bars = new();

    public StubMarketDataProvider Add(string symbol, List<Bar> bars)
    {
        _bars[symbol.ToUpperInvariant()] = bars;
        return this;
    }

    public Task<PriceSeries> GetSeriesAsync(string symbol, Timeframe timeframe, CancellationToken cancellationToken = default)
    {
        if (!_bars.TryGetValue(symbol.ToUpperInvariant(), out var bars))
        {
            return Task.FromException<PriceSeries>(new MarketDataException($"Symbole inconnu : {symbol}"));
        }

        return Task.FromResult(new PriceSeries(symbol, timeframe, bars));
    }
}
