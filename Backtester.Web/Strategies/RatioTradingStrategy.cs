using Backtester.Web.Domain;
using Backtester.Web.Indicators;

namespace Backtester.Web.Strategies;

[StrategyInfo("ratio-trading", "Ratio trading (2 assets)", Order = 6, AssetCount = 2,
    Description = "Z-score of the log of the A/B ratio. Ratio too high: sell A and buy B; too low: buy A and sell B; exit when the z-score returns near 0. Each leg weighs 50% (gross exposure 100%).")]
public sealed class RatioTradingStrategy : IStrategy, ISymbolBound
{
    [Param("Z-score window", Min = 5, Max = 500)]
    public int Window { get; set; } = 60;

    [Param("Entry threshold (in standard deviations)", Min = 0.5, Max = 5)]
    public double EntryZ { get; set; } = 2.0;

    [Param("Exit threshold (in standard deviations)", Min = 0, Max = 4)]
    public double ExitZ { get; set; } = 0.5;

    public string? SymbolA { get; set; }

    public string? SymbolB { get; set; }

    public string Name => $"Ratio trading (window {Window}, entry {EntryZ}σ)";

    public int WarmupBars => Window;

    public void Bind(IReadOnlyList<string> symbols)
    {
        SymbolA = symbols[0];
        SymbolB = symbols[1];
    }

    /// <summary>
    /// State of each bar: +1 = long A / short B, -1 = short A / long B, 0 = flat.
    /// State i only uses bars ≤ i.
    /// </summary>
    public int[] ComputeStates(IReadOnlyList<Bar> barsA, IReadOnlyList<Bar> barsB)
    {
        if (ExitZ >= EntryZ)
        {
            throw new InvalidOperationException("The exit threshold must be smaller than the entry threshold.");
        }

        if (barsA.Count != barsB.Count)
        {
            throw new InvalidOperationException("Both assets must have the same number of bars.");
        }

        var logRatio = TechnicalIndicators.LogRatio(
            TechnicalIndicators.Closes(barsA), TechnicalIndicators.Closes(barsB));
        var z = TechnicalIndicators.RollingZScore(logRatio, Window);

        var states = new int[barsA.Count];
        var state = 0;
        for (var i = 0; i < states.Length; i++)
        {
            if (double.IsNaN(z[i]))
            {
                state = 0;
            }
            else if (state == 0)
            {
                if (z[i] > EntryZ)
                {
                    state = -1;
                }
                else if (z[i] < -EntryZ)
                {
                    state = 1;
                }
            }
            else if (state == 1 && z[i] >= -ExitZ)
            {
                state = 0;
            }
            else if (state == -1 && z[i] <= ExitZ)
            {
                state = 0;
            }

            states[i] = state;
        }

        return states;
    }

    public TargetWeights OnBar(StrategyContext context)
    {
        var symbols = context.Symbols.ToList();
        var a = SymbolA ?? (symbols.Count > 0 ? symbols[0] : null);
        var b = SymbolB ?? (symbols.Count > 1 ? symbols[1] : null);
        if (a is null || b is null || string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Ratio trading requires two distinct assets.");
        }

        var states = ComputeStates(context.History(a), context.History(b));
        var state = states[states.Length - 1];
        return new TargetWeights().Set(a, 0.5m * state).Set(b, -0.5m * state);
    }
}
