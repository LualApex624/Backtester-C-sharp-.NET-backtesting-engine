using Backtester.Web.Domain;
using Backtester.Web.Engine;
using Backtester.Web.Metrics;

namespace Backtester.Web.Services;

/// <summary>Ce que l'utilisateur demande : stratégie, actifs, période, paramètres, coûts.</summary>
public sealed record BacktestRequest(
    string StrategyId,
    IReadOnlyList<string> Symbols,
    Timeframe Timeframe,
    DateOnly? From,
    DateOnly? To,
    IReadOnlyDictionary<string, object>? Parameters,
    BacktestSettings Settings);

/// <summary>Résultat complet d'un lancement : la stratégie et son benchmark Buy &amp; Hold sur les mêmes dates.</summary>
public sealed record BacktestRun(
    BacktestRequest Request,
    IReadOnlyList<string> Symbols,
    BacktestResult Result,
    PerformanceMetrics Metrics,
    BacktestResult Benchmark,
    PerformanceMetrics BenchmarkMetrics);
