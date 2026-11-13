using Backtester.Tests.Engine;
using Backtester.Web.Domain;
using Backtester.Web.Engine;
using Backtester.Web.Strategies;

namespace Backtester.Tests.Strategies;

// Valeurs attendues calculées à la main, puis recoupées par une simulation indépendante.
public class StrategyBehaviorTests
{
    [Fact]
    public void Sma_crossover_buys_on_golden_cross_and_sells_on_death_cross()
    {
        var bars = StrategyTestData.BarsFromCloses(10, 9, 8, 9, 10, 11, 10, 9, 8);
        var strategy = new SmaCrossoverStrategy { ShortPeriod = 2, LongPeriod = 3 };

        var weights = strategy.ComputeWeights(bars);

        Assert.Equal(new[] { 0m, 0m, 0m, 0m, 1m, 1m, 1m, 0m, 0m }, weights);
    }

    [Fact]
    public void Sma_crossover_rejects_short_period_not_below_long_period()
    {
        var strategy = new SmaCrossoverStrategy { ShortPeriod = 100, LongPeriod = 50 };

        Assert.Throws<InvalidOperationException>(
            () => strategy.ComputeWeights(StrategyTestData.BarsFromCloses(1, 2, 3)));
    }

    [Fact]
    public void Rsi_buys_when_oversold_holds_between_thresholds_and_sells_when_overbought()
    {
        // RSI(2) : -, -, 0, 50, 75, 87,5
        var bars = StrategyTestData.BarsFromCloses(10, 9, 8, 9, 10, 11);
        var strategy = new RsiMeanReversionStrategy { Period = 2, Oversold = 30, Overbought = 70 };

        var weights = strategy.ComputeWeights(bars);

        Assert.Equal(new[] { 0m, 0m, 1m, 1m, 0m, 0m }, weights);
    }

    [Fact]
    public void Bollinger_exits_at_the_middle_band_by_default()
    {
        var bars = StrategyTestData.BarsFromCloses(10, 10, 10, 8, 10, 12);
        var strategy = new BollingerMeanReversionStrategy { Period = 3, NumStdDev = 1.0, ExitAtMiddle = true };

        Assert.Equal(new[] { 0m, 0m, 0m, 1m, 0m, 0m }, strategy.ComputeWeights(bars));
    }

    [Fact]
    public void Bollinger_can_exit_at_the_upper_band()
    {
        var bars = StrategyTestData.BarsFromCloses(10, 10, 10, 8, 10, 12);
        var strategy = new BollingerMeanReversionStrategy { Period = 3, NumStdDev = 1.0, ExitAtMiddle = false };

        Assert.Equal(new[] { 0m, 0m, 0m, 1m, 1m, 0m }, strategy.ComputeWeights(bars));
    }

    [Fact]
    public void Macd_enters_after_the_trough_and_exits_after_the_peak()
    {
        // Cosinus de période 120 : creux en 0, 120, 240 ; sommets en 60, 180.
        // La simulation indépendante donne : entrée en 112, sortie en 172, nouvelle entrée en 232.
        var closes = Enumerable.Range(0, 240)
            .Select(i => 100 - 20 * Math.Cos(2 * Math.PI * i / 120))
            .ToArray();

        var weights = new MacdMomentumStrategy().ComputeWeights(StrategyTestData.BarsFromCloses(closes));

        var firstEntry = Array.FindIndex(weights, w => w == 1m);
        Assert.InRange(firstEntry, 100, 125);
        Assert.All(weights.Take(100), w => Assert.Equal(0m, w));

        var firstExit = Array.FindIndex(weights, firstEntry, w => w == 0m);
        Assert.InRange(firstExit, 150, 185);
    }

    [Fact]
    public void Donchian_buys_on_breakout_and_sells_below_support()
    {
        var bars = StrategyTestData.BarsFromCloses(10, 10, 10, 15, 16, 12, 8, 7);
        var strategy = new DonchianBreakoutStrategy { EntryPeriod = 3, ExitPeriod = 2 };

        Assert.Equal(new[] { 0m, 0m, 0m, 1m, 1m, 0m, 0m, 0m }, strategy.ComputeWeights(bars));
    }

    [Fact]
    public void Ratio_trading_states_follow_the_zscore_of_the_log_ratio()
    {
        // log(A/B) = 0, 0, 0, 0,3, 0,3, 0,3, 0, 0  =>  z = -, -, 0, 1,41, 0,71, 0, -1,41, -0,71
        double[] logRatio = { 0, 0, 0, 0.3, 0.3, 0.3, 0, 0 };
        var a = StrategyTestData.BarsFromCloses(logRatio.Select(x => 100 * Math.Exp(x)).ToArray());
        var b = StrategyTestData.BarsFromCloses(Enumerable.Repeat(100.0, 8).ToArray());
        var strategy = new RatioTradingStrategy { Window = 3, EntryZ = 1.0, ExitZ = 0.5 };

        var states = strategy.ComputeStates(a, b);

        Assert.Equal(new[] { 0, 0, 0, -1, -1, 0, 1, 1 }, states);
    }

    [Fact]
    public void Ratio_trading_returns_half_weights_on_each_leg()
    {
        double[] logRatio = { 0, 0, 0, 0.3, 0.3, 0.3, 0, 0 };
        var a = StrategyTestData.BarsFromCloses(logRatio.Select(x => 100 * Math.Exp(x)).ToArray());
        var b = StrategyTestData.BarsFromCloses(Enumerable.Repeat(100.0, 8).ToArray());
        var strategy = new RatioTradingStrategy
        {
            Window = 3, EntryZ = 1.0, ExitZ = 0.5, SymbolA = "AAA", SymbolB = "BBB"
        };
        var context = new StrategyContext(
            new DateOnly(2026, 1, 12),
            new Dictionary<string, BarHistory>
            {
                ["AAA"] = new BarHistory(a, 8),
                ["BBB"] = new BarHistory(b, 8)
            });

        var weights = strategy.OnBar(context);   // dernier état : +1 (long A, short B)

        Assert.Equal(0.5m, weights.Get("AAA"));
        Assert.Equal(-0.5m, weights.Get("BBB"));
    }

    [Fact]
    public void Buy_and_hold_matches_the_price_ratio_through_the_engine()
    {
        decimal[] opens = { 100m, 106m, 111m, 107m };
        decimal[] closes = { 105m, 110m, 108m, 120m };
        var market = new MarketData(new[] { EngineTestData.Series("AAA", opens, closes) });

        var result = new BacktestEngine().Run(
            new BuyAndHoldStrategy(), market, new BacktestSettings { FeeBps = 0m, SlippageBps = 0m });

        Assert.Equal(10_000m / 106m * 120m, result.FinalEquity, 6);   // acheté à 106 (ouverture du 2e jour)
    }
}
