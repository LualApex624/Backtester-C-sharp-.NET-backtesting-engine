using Backtester.Web.Domain;
using Backtester.Web.Engine;

namespace Backtester.Tests.Engine;

public class BacktestEngineTests
{
    // Dates: 2026-01-05, 06, 07, 08. Opens and closes chosen for hand calculations.
    private static readonly decimal[] Opens = { 100m, 106m, 111m, 107m };
    private static readonly decimal[] Closes = { 105m, 110m, 108m, 120m };

    private static MarketData Market() => new(new[] { EngineTestData.Series("AAA", Opens, Closes) });

    private static BacktestSettings NoCosts => new() { FeeBps = 0m, SlippageBps = 0m };

    private static FuncStrategy Always(decimal weight) =>
        new(_ => new TargetWeights().Set("AAA", weight));

    private static BacktestResult Run(IStrategy strategy, MarketData market, BacktestSettings settings) =>
        new BacktestEngine().Run(strategy, market, settings);

    [Fact]
    public void Buy_is_executed_at_next_open_not_at_signal_close()
    {
        var result = Run(Always(1m), Market(), NoCosts);

        var fill = Assert.Single(result.Fills);
        Assert.Equal(new DateOnly(2026, 1, 6), fill.Date);   // signal at the close of the 5th, execution at the open of the 6th
        Assert.Equal(106m, fill.Price);
        Assert.Equal(10_000m / 106m, fill.Quantity, 6);
    }

    [Fact]
    public void Equity_curve_has_one_point_per_aligned_bar()
    {
        var result = Run(Always(1m), Market(), NoCosts);

        Assert.Equal(4, result.Equity.Count);
        Assert.Equal(10_000m, result.Equity[0].Equity);       // no position before the first execution
    }

    [Fact]
    public void Final_equity_matches_hand_computation()
    {
        var result = Run(Always(1m), Market(), NoCosts);

        // 10,000 / 106 shares, valued at the last close (120)
        Assert.Equal(10_000m / 106m * 120m, result.FinalEquity, 6);
    }

    [Fact]
    public void Costs_reduce_final_equity()
    {
        var free = Run(Always(1m), Market(), NoCosts);
        var costly = Run(Always(1m), Market(), new BacktestSettings { FeeBps = 10m, SlippageBps = 10m });

        Assert.True(costly.FinalEquity < free.FinalEquity);
        Assert.True(costly.Fills[0].Fee > 0m);
    }

    [Fact]
    public void Slippage_makes_buys_more_expensive()
    {
        var result = Run(Always(1m), Market(), new BacktestSettings { FeeBps = 0m, SlippageBps = 100m });

        Assert.Equal(107.06m, result.Fills[0].Price, 6);      // 106 × 1.01
    }

    [Fact]
    public void Short_position_loses_when_price_rises()
    {
        var result = Run(Always(-1m), Market(), NoCosts);

        // short sale of 10,000 / 106 shares at 106; close at 110: loss of 4 per share
        Assert.Equal(10_000m - 10_000m / 106m * 4m, result.Equity[1].Equity, 6);
    }

    [Fact]
    public void Round_trip_realizes_the_expected_pnl()
    {
        // Long after the 1st close, flat after the 3rd (3 visible bars).
        var strategy = new FuncStrategy(
            ctx => new TargetWeights().Set("AAA", ctx.History("AAA").Count >= 3 ? 0m : 1m));

        var result = Run(strategy, Market(), NoCosts);

        var quantity = 10_000m / 106m;
        Assert.Equal(2, result.Fills.Count);
        Assert.Equal(0m, result.Fills[0].RealizedPnl);
        Assert.Equal(-quantity, result.Fills[1].Quantity, 6);
        Assert.Equal(quantity * (107m - 106m), result.Fills[1].RealizedPnl, 6);   // buy 106, sell 107
        Assert.Equal(10_000m + quantity, result.FinalEquity, 6);
    }

    [Fact]
    public void Strategy_is_not_called_before_warmup()
    {
        var seen = new List<int>();
        var strategy = new FuncStrategy(
            ctx =>
            {
                seen.Add(ctx.History("AAA").Count);
                return new TargetWeights();
            },
            warmupBars: 3);

        Run(strategy, Market(), NoCosts);

        Assert.Equal(new[] { 3 }, seen);
    }

    [Fact]
    public void Gross_exposure_above_limit_is_rejected()
    {
        var market = new MarketData(new[]
        {
            EngineTestData.Series("AAA", Opens, Closes),
            EngineTestData.Series("BBB", Opens, Closes)
        });
        var strategy = new FuncStrategy(_ => new TargetWeights().Set("AAA", 1m).Set("BBB", 1m));

        Assert.Throws<InvalidOperationException>(() => Run(strategy, market, NoCosts));
    }

    [Fact]
    public void Dollar_neutral_weights_are_accepted()
    {
        var market = new MarketData(new[]
        {
            EngineTestData.Series("AAA", Opens, Closes),
            EngineTestData.Series("BBB", Opens, Closes)
        });
        var strategy = new FuncStrategy(_ => new TargetWeights().Set("AAA", 0.5m).Set("BBB", -0.5m));

        var result = Run(strategy, market, NoCosts);

        Assert.Equal(2, result.Fills.Count);
    }

    [Fact]
    public void Weight_on_unknown_symbol_is_rejected()
    {
        var strategy = new FuncStrategy(_ => new TargetWeights().Set("ZZZ", 0.5m));

        Assert.Throws<InvalidOperationException>(() => Run(strategy, Market(), NoCosts));
    }

    [Fact]
    public void Non_positive_initial_capital_is_rejected()
    {
        Assert.Throws<ArgumentException>(
            () => Run(Always(1m), Market(), new BacktestSettings { InitialCapital = 0m }));
    }
}
