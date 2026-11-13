using Backtester.Web.Indicators;
using static Backtester.Tests.Indicators.SeriesAssert;

namespace Backtester.Tests.Indicators;

public class MovingAverageTests
{
    [Fact]
    public void Sma_matches_hand_computed_values()
    {
        var sma = TechnicalIndicators.Sma(new double[] { 1, 2, 3, 4, 5 }, 3);

        SeriesAssert.Equal(new[] { NaN, NaN, 2.0, 3.0, 4.0 }, sma);
    }

    [Fact]
    public void Ema_is_seeded_with_sma_then_smoothed()
    {
        // alpha = 0,5 ; graine = SMA(10, 11, 12) = 11
        var ema = TechnicalIndicators.Ema(new double[] { 10, 11, 12, 11, 10 }, 3);

        SeriesAssert.Equal(new[] { NaN, NaN, 11.0, 11.0, 10.5 }, ema);
    }

    [Fact]
    public void Bollinger_uses_population_standard_deviation()
    {
        var bands = TechnicalIndicators.Bollinger(new double[] { 1, 2, 3, 4, 5 }, 3, 2.0);
        var std = Math.Sqrt(2.0 / 3.0); // fenêtre {1,2,3} : variance de population = 2/3

        SeriesAssert.Equal(new[] { NaN, NaN, 2.0, 3.0, 4.0 }, bands.Middle);
        SeriesAssert.Equal(new[] { NaN, NaN, 2 + 2 * std, 3 + 2 * std, 4 + 2 * std }, bands.Upper);
        SeriesAssert.Equal(new[] { NaN, NaN, 2 - 2 * std, 3 - 2 * std, 4 - 2 * std }, bands.Lower);
    }

    [Fact]
    public void ZScore_matches_hand_computed_value()
    {
        var z = TechnicalIndicators.RollingZScore(new double[] { 1, 2, 3 }, 3);

        // (3 - 2) / sqrt(2/3) = sqrt(1,5)
        SeriesAssert.Equal(new[] { NaN, NaN, Math.Sqrt(1.5) }, z);
    }

    [Fact]
    public void ZScore_of_flat_window_is_zero()
    {
        var z = TechnicalIndicators.RollingZScore(new double[] { 5, 5, 5 }, 3);

        SeriesAssert.Equal(new[] { NaN, NaN, 0.0 }, z);
    }
}
