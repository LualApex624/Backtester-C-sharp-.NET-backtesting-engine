namespace Backtester.Web.Metrics;

/// <summary>
/// Performance indicators of a backtest. Returns are fractions (0.10 = +10%).
/// <c>MaxDrawdown</c> is negative or zero (-0.25 = a maximum drop of 25% from a peak).
/// </summary>
public sealed record PerformanceMetrics(
    decimal InitialCapital,
    decimal FinalEquity,
    double TotalReturn,
    double Cagr,
    double AverageReturn,
    double Volatility,
    double Sharpe,
    double MaxDrawdown,
    int TradeCount,
    int ClosedTradeCount,
    double WinRate);
