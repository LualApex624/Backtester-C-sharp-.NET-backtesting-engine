using Backtester.Web.Domain;
using Backtester.Web.Engine;
using Backtester.Web.Metrics;

namespace Backtester.Web.Services;

/// <summary>What the user asks for: strategy, assets, period, parameters, costs.</summary>
public sealed record BacktestRequest(
    string StrategyId,
    IReadOnlyList<string> Symbols,
    Timeframe Timeframe,
    DateOnly? From,
    DateOnly? To,
    IReadOnlyDictionary<string, object>? Parameters,
    BacktestSettings Settings);

/// <summary>Complete result of a run: the strategy and its Buy &amp; Hold benchmark over the same dates.</summary>
public sealed record BacktestRun(
    BacktestRequest Request,
    IReadOnlyList<string> Symbols,
    BacktestResult Result,
    PerformanceMetrics Metrics,
    BacktestResult Benchmark,
    PerformanceMetrics BenchmarkMetrics);
