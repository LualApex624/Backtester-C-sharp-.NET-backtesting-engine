using Backtester.Web.Domain;

namespace Backtester.Web.Strategies;

/// <summary>A strategy that needs to know which symbols it trades.</summary>
public interface ISymbolBound
{
    void Bind(IReadOnlyList<string> symbols);
}

/// <summary>
/// Base class for single-asset strategies. A strategy keeps NO state between calls: at each close,
/// <see cref="ComputeWeights"/> recomputes the target weight of every bar of the visible history
/// (bar i's weight only uses bars ≤ i) and the last one is kept. This is simple, testable
/// and free of look-ahead by construction.
/// </summary>
public abstract class SingleAssetStrategy : IStrategy, ISymbolBound
{
    /// <summary>Traded symbol; by default, the first symbol of the market.</summary>
    public string? Symbol { get; set; }

    public abstract string Name { get; }

    public abstract int WarmupBars { get; }

    /// <summary>Target weight for each bar of <paramref name="bars"/> (same length). Weight i only uses bars ≤ i.</summary>
    public abstract decimal[] ComputeWeights(IReadOnlyList<Bar> bars);

    public TargetWeights OnBar(StrategyContext context)
    {
        var symbol = Symbol ?? context.Symbols.First();
        var weights = ComputeWeights(context.History(symbol));
        return new TargetWeights().Set(symbol, weights[weights.Length - 1]);
    }

    public void Bind(IReadOnlyList<string> symbols)
    {
        Symbol = symbols[0];
    }
}
