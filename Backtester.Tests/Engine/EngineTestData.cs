using Backtester.Web.Domain;

namespace Backtester.Tests.Engine;

internal static class EngineTestData
{
    /// <summary>Daily series starting 2026-01-05 (+ offset), with the given opens and closes.</summary>
    public static PriceSeries Series(
        string symbol,
        decimal[] opens,
        decimal[] closes,
        int startOffsetDays = 0,
        Timeframe timeframe = Timeframe.Daily)
    {
        var start = new DateOnly(2026, 1, 5).AddDays(startOffsetDays);
        var bars = new List<Bar>();
        for (var i = 0; i < opens.Length; i++)
        {
            var high = Math.Max(opens[i], closes[i]) + 1m;
            var low = Math.Min(opens[i], closes[i]) - 1m;
            bars.Add(new Bar(start.AddDays(i), opens[i], high, low, closes[i], 1_000));
        }

        return new PriceSeries(symbol, timeframe, bars);
    }
}

/// <summary>Test strategy: the decision is a function of the context.</summary>
internal sealed class FuncStrategy : IStrategy
{
    private readonly Func<StrategyContext, TargetWeights> _decide;

    public FuncStrategy(Func<StrategyContext, TargetWeights> decide, int warmupBars = 1, string name = "test")
    {
        _decide = decide;
        WarmupBars = warmupBars;
        Name = name;
    }

    public string Name { get; }

    public int WarmupBars { get; }

    public TargetWeights OnBar(StrategyContext context) => _decide(context);
}
