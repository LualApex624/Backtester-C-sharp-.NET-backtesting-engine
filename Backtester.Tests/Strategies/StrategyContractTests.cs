using Backtester.Web.Domain;
using Backtester.Web.Engine;
using Backtester.Web.Metrics;
using Backtester.Web.Strategies;

namespace Backtester.Tests.Strategies;

public class StrategyContractTests
{
    [Fact]
    public void Single_asset_strategies_never_look_ahead()
    {
        var full = StrategyTestData.SineBars(320);
        var prefix = full.Take(250).ToList();

        foreach (var descriptor in StrategyCatalog.All.Where(d => d.AssetCount == 1))
        {
            var strategy = (SingleAssetStrategy)StrategyCatalog.Create(descriptor.Id);

            var onFull = strategy.ComputeWeights(full);
            var onPrefix = strategy.ComputeWeights(prefix);

            Assert.True(
                onPrefix.SequenceEqual(onFull.Take(250)),
                $"Look-ahead detected: {descriptor.Id}");
        }
    }

    [Fact]
    public void Ratio_trading_never_looks_ahead()
    {
        var a = StrategyTestData.SineBars(320);
        var b = StrategyTestData.SineBars(320, phase: 1.5);
        var strategy = new RatioTradingStrategy();

        var onFull = strategy.ComputeStates(a, b);
        var onPrefix = strategy.ComputeStates(a.Take(250).ToList(), b.Take(250).ToList());

        Assert.True(onPrefix.SequenceEqual(onFull.Take(250)), "Look-ahead detected: ratio-trading");
    }

    [Fact]
    public void Every_strategy_runs_through_the_engine_and_metrics()
    {
        var market = new MarketData(new[]
        {
            new PriceSeries("AAA", Timeframe.Daily, StrategyTestData.SineBars(300)),
            new PriceSeries("BBB", Timeframe.Daily, StrategyTestData.SineBars(300, phase: 1.5))
        });

        foreach (var descriptor in StrategyCatalog.All)
        {
            var strategy = StrategyCatalog.Create(descriptor.Id, null, new[] { "AAA", "BBB" });

            var result = new BacktestEngine().Run(strategy, market, new BacktestSettings());
            var metrics = PerformanceCalculator.Compute(result, Timeframe.Daily);

            Assert.Equal(300, result.Equity.Count);
            Assert.False(double.IsNaN(metrics.Sharpe), descriptor.Id);
        }
    }
}
