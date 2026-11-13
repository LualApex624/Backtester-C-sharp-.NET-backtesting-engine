using System.Globalization;

namespace Backtester.Web.Services;

/// <summary>Metrics table shared by the page and the report.</summary>
public static class RunSummary
{
    public static IEnumerable<(string Label, string Strategy, string Benchmark)> MetricRows(BacktestRun run)
    {
        var m = run.Metrics;
        var b = run.BenchmarkMetrics;
        yield return ("Final capital", Fmt.Money(m.FinalEquity), Fmt.Money(b.FinalEquity));
        yield return ("Cumulative return", Fmt.Percent(m.TotalReturn), Fmt.Percent(b.TotalReturn));
        yield return ("Annualized return", Fmt.Percent(m.Cagr), Fmt.Percent(b.Cagr));
        yield return ("Average return per period", Fmt.Percent(m.AverageReturn), Fmt.Percent(b.AverageReturn));
        yield return ("Annualized volatility", Fmt.Percent(m.Volatility), Fmt.Percent(b.Volatility));
        yield return ("Sharpe ratio", Fmt.Number(m.Sharpe), Fmt.Number(b.Sharpe));
        yield return ("Maximum drawdown", Fmt.Percent(m.MaxDrawdown), Fmt.Percent(b.MaxDrawdown));
        yield return ("Orders executed", m.TradeCount.ToString(CultureInfo.InvariantCulture), b.TradeCount.ToString(CultureInfo.InvariantCulture));
        yield return ("Closed positions", m.ClosedTradeCount.ToString(CultureInfo.InvariantCulture), b.ClosedTradeCount.ToString(CultureInfo.InvariantCulture));
        yield return ("Win rate", Fmt.Percent(m.WinRate), Fmt.Percent(b.WinRate));
    }
}
