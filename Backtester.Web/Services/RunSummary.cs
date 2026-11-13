using System.Globalization;

namespace Backtester.Web.Services;

/// <summary>Tableau des indicateurs, partagé par la page et le rapport.</summary>
public static class RunSummary
{
    public static IEnumerable<(string Label, string Strategy, string Benchmark)> MetricRows(BacktestRun run)
    {
        var m = run.Metrics;
        var b = run.BenchmarkMetrics;
        yield return ("Capital final", Fmt.Money(m.FinalEquity), Fmt.Money(b.FinalEquity));
        yield return ("Rendement cumulé", Fmt.Percent(m.TotalReturn), Fmt.Percent(b.TotalReturn));
        yield return ("Rendement annualisé", Fmt.Percent(m.Cagr), Fmt.Percent(b.Cagr));
        yield return ("Rendement moyen par période", Fmt.Percent(m.AverageReturn), Fmt.Percent(b.AverageReturn));
        yield return ("Volatilité annualisée", Fmt.Percent(m.Volatility), Fmt.Percent(b.Volatility));
        yield return ("Ratio de Sharpe", Fmt.Number(m.Sharpe), Fmt.Number(b.Sharpe));
        yield return ("Drawdown maximal", Fmt.Percent(m.MaxDrawdown), Fmt.Percent(b.MaxDrawdown));
        yield return ("Ordres exécutés", m.TradeCount.ToString(CultureInfo.InvariantCulture), b.TradeCount.ToString(CultureInfo.InvariantCulture));
        yield return ("Positions clôturées", m.ClosedTradeCount.ToString(CultureInfo.InvariantCulture), b.ClosedTradeCount.ToString(CultureInfo.InvariantCulture));
        yield return ("Taux de réussite", Fmt.Percent(m.WinRate), Fmt.Percent(b.WinRate));
    }
}
