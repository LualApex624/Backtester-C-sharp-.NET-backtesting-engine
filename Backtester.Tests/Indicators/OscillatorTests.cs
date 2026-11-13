using Backtester.Web.Indicators;
using static Backtester.Tests.Indicators.SeriesAssert;

namespace Backtester.Tests.Indicators;

public class OscillatorTests
{
    [Fact]
    public void Rsi_matches_hand_computed_values()
    {
        // période 2, variations : +1, -1, +2
        // index 2 : gain moyen 0,5 / perte moyenne 0,5 -> RSI 50
        // index 3 : gain (0,5*1+2)/2 = 1,25 ; perte (0,5*1+0)/2 = 0,25 -> RS 5 -> RSI 100 - 100/6
        var rsi = TechnicalIndicators.Rsi(new double[] { 10, 11, 10, 12 }, 2);

        SeriesAssert.Equal(new[] { NaN, NaN, 50.0, 100.0 - 100.0 / 6.0 }, rsi);
    }

    [Fact]
    public void Rsi_is_100_on_a_rising_series_and_0_on_a_falling_one()
    {
        var rising = Enumerable.Range(1, 20).Select(i => (double)i).ToArray();
        var falling = rising.Reverse().ToArray();

        Assert.Equal(100.0, TechnicalIndicators.Rsi(rising, 14)[^1], 9);
        Assert.Equal(0.0, TechnicalIndicators.Rsi(falling, 14)[^1], 9);
    }

    [Fact]
    public void Macd_of_constant_series_is_zero_after_warmup()
    {
        var values = Enumerable.Repeat(100.0, 60).ToArray();

        var macd = TechnicalIndicators.Macd(values); // 12, 26, 9

        Assert.True(double.IsNaN(macd.Macd[24]));
        Assert.Equal(0.0, macd.Macd[25], 9);          // premier MACD : index 26 - 1
        Assert.True(double.IsNaN(macd.Signal[32]));
        Assert.Equal(0.0, macd.Signal[33], 9);         // premier signal : 25 + 9 - 1
        Assert.Equal(0.0, macd.Histogram[33], 9);
    }

    [Fact]
    public void Macd_is_positive_on_a_rising_series()
    {
        var values = Enumerable.Range(1, 60).Select(i => (double)i).ToArray();

        var macd = TechnicalIndicators.Macd(values);

        Assert.True(macd.Macd[40] > 0);
    }
}
