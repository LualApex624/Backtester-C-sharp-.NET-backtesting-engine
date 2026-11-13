namespace Backtester.Web.Domain;

/// <summary>Strategy contract: at each close, it returns the portfolio's target weights.</summary>
public interface IStrategy
{
    string Name { get; }

    /// <summary>Number of bars needed before a signal can be produced (indicator warm-up).</summary>
    int WarmupBars { get; }

    /// <summary>
    /// Called at the close of each bar. The engine executes the corresponding orders
    /// at the open of the next bar (decision D8).
    /// </summary>
    TargetWeights OnBar(StrategyContext context);
}
