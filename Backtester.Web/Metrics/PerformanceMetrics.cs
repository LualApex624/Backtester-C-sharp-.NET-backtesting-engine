namespace Backtester.Web.Metrics;

/// <summary>
/// Indicateurs de performance d'un backtest. Les rendements sont des fractions (0,10 = +10 %).
/// <c>MaxDrawdown</c> est négatif ou nul (-0,25 = baisse maximale de 25 % depuis un sommet).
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
