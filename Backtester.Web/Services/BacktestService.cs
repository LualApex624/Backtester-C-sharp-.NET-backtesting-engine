using Backtester.Web.Data;
using Backtester.Web.Domain;
using Backtester.Web.Engine;
using Backtester.Web.Metrics;
using Backtester.Web.Strategies;

namespace Backtester.Web.Services;

/// <summary>Chains: data → alignment → strategy → engine → metrics, plus the Buy &amp; Hold benchmark.</summary>
public sealed class BacktestService
{
    private readonly IMarketDataProvider _provider;

    public BacktestService(IMarketDataProvider provider)
    {
        _provider = provider;
    }

    public async Task<BacktestRun> RunAsync(BacktestRequest request, CancellationToken cancellationToken = default)
    {
        var descriptor = StrategyCatalog.Get(request.StrategyId);

        var symbols = request.Symbols
            .Select(s => s.Trim().ToUpperInvariant())
            .Where(s => s.Length > 0)
            .Distinct()
            .ToList();
        if (symbols.Count < descriptor.AssetCount)
        {
            throw new ArgumentException($"\"{descriptor.DisplayName}\" needs {descriptor.AssetCount} distinct asset(s).");
        }

        symbols = symbols.Take(descriptor.AssetCount).ToList();

        if (request.From is { } from && request.To is { } to && from > to)
        {
            throw new ArgumentException("The start date must be before the end date.");
        }

        var series = new List<PriceSeries>();
        foreach (var symbol in symbols)
        {
            var full = await _provider.GetSeriesAsync(symbol, request.Timeframe, cancellationToken);
            var bars = full.Bars
                .Where(b => (request.From is null || b.Date >= request.From) && (request.To is null || b.Date <= request.To))
                .ToList();
            if (bars.Count < 2)
            {
                throw new ArgumentException($"Not enough data for {symbol} over the chosen period.");
            }

            series.Add(new PriceSeries(symbol, request.Timeframe, bars));
        }

        var market = new MarketData(series);
        var strategy = StrategyCatalog.Create(request.StrategyId, request.Parameters, symbols);
        var engine = new BacktestEngine();

        var result = engine.Run(strategy, market, request.Settings);
        var metrics = PerformanceCalculator.Compute(result, request.Timeframe);

        // Benchmark: buy and hold the first asset over exactly the same dates as the strategy.
        var benchSymbol = symbols[0];
        var benchBars = Enumerable.Range(0, market.Count).Select(i => market.BarAt(benchSymbol, i));
        var benchMarket = new MarketData(new[] { new PriceSeries(benchSymbol, request.Timeframe, benchBars) });
        var benchmark = engine.Run(new BuyAndHoldStrategy(), benchMarket, request.Settings);
        var benchmarkMetrics = PerformanceCalculator.Compute(benchmark, request.Timeframe);

        return new BacktestRun(request, symbols, result, metrics, benchmark, benchmarkMetrics);
    }
}
