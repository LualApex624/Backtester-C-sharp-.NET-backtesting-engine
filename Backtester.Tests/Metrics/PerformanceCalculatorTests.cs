using Backtester.Tests.Engine;
using Backtester.Web.Domain;
using Backtester.Web.Engine;
using Backtester.Web.Metrics;

namespace Backtester.Tests.Metrics;

public class PerformanceCalculatorTests
{
    // Capital initial par défaut : 10 000. Rendements de la série ci-dessous : +10 %, -10 %, +10 %.
    private static readonly decimal[] Wave = { 10_000m, 11_000m, 9_900m, 10_890m };

    private static BacktestResult Result(decimal[] equities, IEnumerable<Fill>? fills = null, int stepDays = 1)
    {
        var start = new DateOnly(2026, 1, 5);
        var points = equities.Select((e, i) => new EquityPoint(start.AddDays(i * stepDays), e)).ToList();
        return new BacktestResult("t", new BacktestSettings(), points, (fills ?? Enumerable.Empty<Fill>()).ToList());
    }

    [Fact]
    public void Total_return_is_final_over_initial_minus_one()
    {
        var metrics = PerformanceCalculator.Compute(Result(Wave), Timeframe.Daily);

        Assert.Equal(0.089, metrics.TotalReturn, 9);
        Assert.Equal(10_890m, metrics.FinalEquity);
    }

    [Fact]
    public void Max_drawdown_is_the_largest_fall_from_a_peak()
    {
        var metrics = PerformanceCalculator.Compute(Result(Wave), Timeframe.Daily);

        Assert.Equal(-0.1, metrics.MaxDrawdown, 9);   // sommet 11 000, creux 9 900
    }

    [Fact]
    public void Volatility_and_sharpe_match_hand_computation()
    {
        var metrics = PerformanceCalculator.Compute(Result(Wave), Timeframe.Daily);

        var mean = 0.1 / 3.0;
        var std = Math.Sqrt(0.12 / 9.0);   // écart-type d'échantillon de (+0,1 ; -0,1 ; +0,1)
        Assert.Equal(mean, metrics.AverageReturn, 9);
        Assert.Equal(std * Math.Sqrt(252), metrics.Volatility, 9);
        Assert.Equal(mean / std * Math.Sqrt(252), metrics.Sharpe, 9);
    }

    [Fact]
    public void Risk_free_rate_lowers_the_sharpe_ratio()
    {
        var withoutRate = PerformanceCalculator.Compute(Result(Wave), Timeframe.Daily);
        var withRate = PerformanceCalculator.Compute(Result(Wave), Timeframe.Daily, riskFreeRate: 0.02);

        Assert.True(withRate.Sharpe < withoutRate.Sharpe);
    }

    [Fact]
    public void Cagr_is_annualised_over_calendar_days()
    {
        // 10 000 -> 11 000 en 365 jours
        var metrics = PerformanceCalculator.Compute(Result(new[] { 10_000m, 11_000m }, stepDays: 365), Timeframe.Daily);

        var expected = Math.Pow(1.1, 365.25 / 365.0) - 1.0;
        Assert.Equal(expected, metrics.Cagr, 9);
    }

    [Fact]
    public void Flat_equity_gives_zero_risk_metrics()
    {
        var metrics = PerformanceCalculator.Compute(Result(new[] { 10_000m, 10_000m, 10_000m }), Timeframe.Daily);

        Assert.Equal(0.0, metrics.TotalReturn, 9);
        Assert.Equal(0.0, metrics.Volatility, 9);
        Assert.Equal(0.0, metrics.Sharpe, 9);
        Assert.Equal(0.0, metrics.MaxDrawdown, 9);
    }

    [Fact]
    public void Win_rate_counts_closing_fills_only()
    {
        var day = new DateOnly(2026, 1, 6);
        var fills = new[]
        {
            new Fill(day, "AAA", 1m, 100m, 0m, 0m),      // ouverture
            new Fill(day, "AAA", -1m, 150m, 0m, 50m),    // clôture gagnante
            new Fill(day, "AAA", 1m, 100m, 0m, 0m),      // ouverture
            new Fill(day, "AAA", -1m, 80m, 0m, -20m),    // clôture perdante
            new Fill(day, "AAA", 1m, 100m, 0m, 0m),      // ouverture
            new Fill(day, "AAA", -1m, 110m, 0m, 10m)     // clôture gagnante
        };

        var metrics = PerformanceCalculator.Compute(Result(new[] { 10_000m, 10_040m }, fills), Timeframe.Daily);

        Assert.Equal(6, metrics.TradeCount);
        Assert.Equal(3, metrics.ClosedTradeCount);
        Assert.Equal(2.0 / 3.0, metrics.WinRate, 9);
    }

    [Fact]
    public void Periods_per_year_depend_on_timeframe()
    {
        Assert.Equal(252, PerformanceCalculator.PeriodsPerYear(Timeframe.Daily));
        Assert.Equal(52, PerformanceCalculator.PeriodsPerYear(Timeframe.Weekly));
    }

    [Fact]
    public void Fewer_than_two_equity_points_is_rejected()
    {
        Assert.Throws<ArgumentException>(
            () => PerformanceCalculator.Compute(Result(new[] { 10_000m }), Timeframe.Daily));
    }

    [Fact]
    public void Metrics_can_be_computed_from_an_engine_run()
    {
        decimal[] opens = { 100m, 106m, 111m, 107m };
        decimal[] closes = { 105m, 110m, 108m, 120m };
        var market = new MarketData(new[] { EngineTestData.Series("AAA", opens, closes) });
        var buyAndHold = new FuncStrategy(_ => new TargetWeights().Set("AAA", 1m));

        var result = new BacktestEngine().Run(
            buyAndHold, market, new BacktestSettings { FeeBps = 0m, SlippageBps = 0m });
        var metrics = PerformanceCalculator.Compute(result, market.Timeframe);

        Assert.Equal(120.0 / 106.0 - 1.0, metrics.TotalReturn, 9);   // acheté à 106, valorisé à 120
        Assert.Equal(1, metrics.TradeCount);
        Assert.Equal(0, metrics.ClosedTradeCount);
    }
}
