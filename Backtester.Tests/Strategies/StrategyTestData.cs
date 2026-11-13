using Backtester.Web.Domain;

namespace Backtester.Tests.Strategies;

internal static class StrategyTestData
{
    /// <summary>Consecutive daily bars: open = close, high = close + 1, low = close - 1.</summary>
    public static List<Bar> BarsFromCloses(params double[] closes)
    {
        var start = new DateOnly(2026, 1, 5);
        return closes.Select((c, i) =>
        {
            var close = (decimal)c;
            return new Bar(start.AddDays(i), close, close + 1m, close - 1m, close, 1_000);
        }).ToList();
    }

    /// <summary>Smooth series: a sine wave around a slightly rising trend.</summary>
    public static List<Bar> SineBars(int count, double phase = 0)
    {
        var closes = Enumerable.Range(0, count)
            .Select(i => 100 + 15 * Math.Sin(i / 9.0 + phase) + i * 0.05)
            .ToArray();
        return BarsFromCloses(closes);
    }
}
