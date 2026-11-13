using Backtester.Tests.Strategies;
using Backtester.Web.Domain;
using Backtester.Web.Engine;
using Backtester.Web.Services;

namespace Backtester.Tests.Services;

public class BacktestServiceTests
{
    private static readonly DateOnly Start = new(2026, 1, 5);

    private static BacktestService Service() => new(
        new StubMarketDataProvider()
            .Add("AAA", StrategyTestData.SineBars(300))
            .Add("BBB", StrategyTestData.SineBars(300, phase: 1.5)));

    private static BacktestRequest Request(
        string strategyId,
        string[] symbols,
        DateOnly? from = null,
        DateOnly? to = null,
        Dictionary<string, object>? parameters = null) =>
        new(strategyId, symbols, Timeframe.Daily, from, to, parameters, new BacktestSettings());

    [Fact]
    public async Task Runs_a_strategy_and_a_matching_benchmark()
    {
        var run = await Service().RunAsync(Request("sma-crossover", new[] { "aaa" }));

        Assert.Equal(new[] { "AAA" }, run.Symbols);
        Assert.Equal(300, run.Result.Equity.Count);
        Assert.Equal(300, run.Benchmark.Equity.Count);
        Assert.Equal(run.Result.Equity[0].Date, run.Benchmark.Equity[0].Date);
        Assert.Equal("Buy & Hold", run.Benchmark.StrategyName);
    }

    [Fact]
    public async Task Date_range_restricts_the_bars()
    {
        var run = await Service().RunAsync(Request(
            "buy-and-hold", new[] { "AAA" }, Start.AddDays(100), Start.AddDays(199)));

        Assert.Equal(100, run.Result.Equity.Count);
        Assert.Equal(Start.AddDays(100), run.Result.Equity[0].Date);
    }

    [Fact]
    public async Task Parameters_are_applied_to_the_strategy()
    {
        var parameters = new Dictionary<string, object> { ["ShortPeriod"] = "20", ["LongPeriod"] = "100" };

        var run = await Service().RunAsync(Request("sma-crossover", new[] { "AAA" }, parameters: parameters));

        Assert.Contains("20/100", run.Result.StrategyName);
    }

    [Fact]
    public async Task Two_asset_strategy_uses_both_symbols()
    {
        var run = await Service().RunAsync(Request("ratio-trading", new[] { "AAA", "BBB" }));

        Assert.Equal(new[] { "AAA", "BBB" }, run.Symbols);
        Assert.Equal(300, run.Result.Equity.Count);
    }

    [Fact]
    public async Task Too_few_symbols_is_rejected()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => Service().RunAsync(Request("ratio-trading", new[] { "AAA" })));
    }

    [Fact]
    public async Task Unknown_strategy_is_rejected()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => Service().RunAsync(Request("nope", new[] { "AAA" })));
    }

    [Fact]
    public async Task Start_after_end_is_rejected()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => Service().RunAsync(Request("buy-and-hold", new[] { "AAA" }, Start.AddDays(50), Start.AddDays(10))));
    }

    [Fact]
    public async Task Period_without_data_is_rejected()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => Service().RunAsync(Request("buy-and-hold", new[] { "AAA" }, Start.AddDays(1000))));
    }
}
