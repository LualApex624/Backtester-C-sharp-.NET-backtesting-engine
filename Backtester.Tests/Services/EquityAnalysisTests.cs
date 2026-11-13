using Backtester.Web.Engine;
using Backtester.Web.Services;

namespace Backtester.Tests.Services;

public class EquityAnalysisTests
{
    [Fact]
    public void Drawdown_is_measured_from_the_running_peak()
    {
        var start = new DateOnly(2026, 1, 5);
        var equity = new[] { 100m, 110m, 99m, 120m, 90m }
            .Select((e, i) => new EquityPoint(start.AddDays(i), e))
            .ToList();

        var drawdowns = EquityAnalysis.Drawdowns(equity);

        double[] expected = { 0, 0, -0.1, 0, -0.25 };
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i], drawdowns[i], 10);
        }
    }
}
