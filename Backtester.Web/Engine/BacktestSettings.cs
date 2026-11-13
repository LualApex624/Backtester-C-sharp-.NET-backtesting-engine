namespace Backtester.Web.Engine;

/// <summary>Backtest settings (decision D9). 1 bp (basis point) = 0.01%.</summary>
public sealed record BacktestSettings
{
    /// <summary>Starting capital.</summary>
    public decimal InitialCapital { get; init; } = 10_000m;

    /// <summary>Commission, in bps of the traded amount.</summary>
    public decimal FeeBps { get; init; } = 5m;

    /// <summary>Slippage, in bps: we buy slightly above and sell slightly below the open.</summary>
    public decimal SlippageBps { get; init; } = 5m;

    /// <summary>Maximum sum of |weights| (1 = 100%: no leverage).</summary>
    public decimal MaxGrossExposure { get; init; } = 1m;
}
