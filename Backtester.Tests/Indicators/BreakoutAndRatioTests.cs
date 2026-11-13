using Backtester.Web.Indicators;
using static Backtester.Tests.Indicators.SeriesAssert;

namespace Backtester.Tests.Indicators;

public class BreakoutAndRatioTests
{
    [Fact]
    public void HighestPrevious_excludes_the_current_value()
    {
        var highest = TechnicalIndicators.HighestPrevious(new double[] { 1, 3, 2, 5, 4 }, 2);

        SeriesAssert.Equal(new[] { NaN, NaN, 3.0, 3.0, 5.0 }, highest);
    }

    [Fact]
    public void LowestPrevious_excludes_the_current_value()
    {
        var lowest = TechnicalIndicators.LowestPrevious(new double[] { 1, 3, 2, 5, 4 }, 2);

        SeriesAssert.Equal(new[] { NaN, NaN, 1.0, 2.0, 2.0 }, lowest);
    }

    [Fact]
    public void LogRatio_is_the_log_of_a_over_b()
    {
        var ratio = TechnicalIndicators.LogRatio(new[] { Math.E, 1.0 }, new[] { 1.0, Math.E });

        SeriesAssert.Equal(new[] { 1.0, -1.0 }, ratio, 1e-12);
    }
}
