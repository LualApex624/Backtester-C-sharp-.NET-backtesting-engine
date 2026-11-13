using Backtester.Web.Indicators;

namespace Backtester.Tests.Indicators;

public class IndicatorContractTests
{
    private static double[] Series(int length) =>
        Enumerable.Range(0, length).Select(i => 100 + 10 * Math.Sin(i / 5.0) + i * 0.1).ToArray();

    /// <summary>
    /// Anti look-ahead : calculer l'indicateur sur 80 points ou sur les 50 premiers
    /// doit donner exactement les mêmes 50 premières valeurs.
    /// </summary>
    private static void AssertNoLookAhead(Func<double[], double[]> indicator)
    {
        var full = indicator(Series(80));
        var prefix = indicator(Series(50));

        SeriesAssert.Equal(prefix, full.Take(50).ToArray());
    }

    [Fact]
    public void Indicators_never_look_ahead()
    {
        AssertNoLookAhead(v => TechnicalIndicators.Sma(v, 10));
        AssertNoLookAhead(v => TechnicalIndicators.Ema(v, 10));
        AssertNoLookAhead(v => TechnicalIndicators.Rsi(v, 14));
        AssertNoLookAhead(v => TechnicalIndicators.Macd(v).Macd);
        AssertNoLookAhead(v => TechnicalIndicators.Macd(v).Signal);
        AssertNoLookAhead(v => TechnicalIndicators.Macd(v).Histogram);
        AssertNoLookAhead(v => TechnicalIndicators.Bollinger(v, 20).Upper);
        AssertNoLookAhead(v => TechnicalIndicators.Bollinger(v, 20).Lower);
        AssertNoLookAhead(v => TechnicalIndicators.RollingZScore(v, 20));
        AssertNoLookAhead(v => TechnicalIndicators.HighestPrevious(v, 10));
        AssertNoLookAhead(v => TechnicalIndicators.LowestPrevious(v, 10));
    }

    [Fact]
    public void Period_below_one_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TechnicalIndicators.Sma(new double[] { 1, 2 }, 0));
    }

    [Fact]
    public void Macd_requires_fast_period_below_slow_period()
    {
        Assert.Throws<ArgumentException>(() => TechnicalIndicators.Macd(new double[] { 1, 2, 3 }, 26, 12, 9));
    }
}
