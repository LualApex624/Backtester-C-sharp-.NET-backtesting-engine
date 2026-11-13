namespace Backtester.Web.Engine;

/// <summary>Portfolio value at a bar's close.</summary>
public sealed record EquityPoint(DateOnly Date, decimal Equity);

/// <summary>
/// One execution. <c>Quantity</c> is signed (buy &gt; 0, sell &lt; 0). <c>RealizedPnl</c> is 0 for a
/// fill that opens or increases a position; otherwise it is the realized gain, fees included.
/// </summary>
public sealed record Fill(DateOnly Date, string Symbol, decimal Quantity, decimal Price, decimal Fee, decimal RealizedPnl);

/// <summary>Result of a backtest: equity curve (one value per bar) and execution log.</summary>
public sealed record BacktestResult(
    string StrategyName,
    BacktestSettings Settings,
    IReadOnlyList<EquityPoint> Equity,
    IReadOnlyList<Fill> Fills)
{
    public decimal InitialCapital => Settings.InitialCapital;

    public decimal FinalEquity => Equity[Equity.Count - 1].Equity;
}
