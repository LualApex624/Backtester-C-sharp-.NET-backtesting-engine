using System.Globalization;
using System.Net;
using System.Text;
using Backtester.Web.Components.Charts;
using Backtester.Web.Domain;
using Backtester.Web.Strategies;

namespace Backtester.Web.Services;

/// <summary>Generates a standalone HTML report (styles and charts embedded), printable to PDF from the browser.</summary>
public static class ReportBuilder
{
    private const string Css = """
        body { font-family: -apple-system, 'Helvetica Neue', Arial, sans-serif; color: #111827; max-width: 900px; margin: 2rem auto; padding: 0 1rem; line-height: 1.45; }
        h1 { font-size: 1.7rem; margin-bottom: .2rem; } h2 { font-size: 1.2rem; margin-top: 2rem; border-bottom: 1px solid #e5e7eb; padding-bottom: .2rem; }
        table { border-collapse: collapse; width: 100%; font-size: .9rem; margin: .5rem 0; } th, td { border-bottom: 1px solid #e5e7eb; padding: .3rem .5rem; text-align: left; }
        td.n, th.n { text-align: right; } .muted { color: #6b7280; font-size: .85rem; }
        .legend { font-size: .85rem; margin-bottom: 1rem; } .legend span { margin-right: 1rem; } .legend i { display: inline-block; width: 12px; height: 12px; margin-right: 4px; }
        .chart { page-break-inside: avoid; } ul { padding-left: 1.2rem; }
        @media print { body { margin: 0; max-width: none; } h2 { page-break-after: avoid; } tr { page-break-inside: avoid; } }
        """;

    public static string Build(BacktestRun run, DateTime generatedAt, int maxOrders = 200)
    {
        var descriptor = StrategyCatalog.Get(run.Request.StrategyId);
        var m = run.Metrics;
        var b = run.BenchmarkMetrics;
        var equity = run.Result.Equity;
        var dates = equity.Select(e => e.Date).ToList();
        var settings = run.Request.Settings;
        var daily = run.Request.Timeframe == Timeframe.Daily;

        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>Backtest report — ")
          .Append(E(run.Result.StrategyName)).Append("</title><style>").Append(Css).Append("</style></head><body>");

        sb.Append("<h1>Backtest report</h1>");
        sb.Append("<p class=\"muted\">Generated on ").Append(generatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).Append("</p>");

        // 1. Summary
        sb.Append("<h2>1. Summary</h2><p>")
          .Append(E($"Over the period from {dates[0]:yyyy-MM-dd} to {dates[^1]:yyyy-MM-dd} ({dates.Count} {(daily ? "daily" : "weekly")} bars), " +
                    $"the strategy \"{run.Result.StrategyName}\" on {string.Join(" / ", run.Symbols)} returned {Fmt.Percent(m.TotalReturn)} cumulatively, " +
                    $"against {Fmt.Percent(b.TotalReturn)} for a simple Buy & Hold. Its maximum drawdown is {Fmt.Percent(m.MaxDrawdown)} " +
                    $"(Buy & Hold: {Fmt.Percent(b.MaxDrawdown)}) and its Sharpe ratio is {Fmt.Number(m.Sharpe)} (Buy & Hold: {Fmt.Number(b.Sharpe)})."))
          .Append("</p>");

        // 2. Configuration
        sb.Append("<h2>2. Configuration</h2><table>");
        Row(sb, "Strategy", $"{descriptor.DisplayName} — {run.Result.StrategyName}");
        Row(sb, "Description", descriptor.Description);
        Row(sb, "Asset(s)", string.Join(" / ", run.Symbols));
        Row(sb, "Frequency", daily ? "Daily" : "Weekly");
        Row(sb, "Period analyzed", $"{dates[0]:yyyy-MM-dd} → {dates[^1]:yyyy-MM-dd}");
        Row(sb, "Starting capital", Fmt.Money(settings.InitialCapital));
        Row(sb, "Fees / slippage", $"{settings.FeeBps.ToString(CultureInfo.InvariantCulture)} bps / {settings.SlippageBps.ToString(CultureInfo.InvariantCulture)} bps per order");
        foreach (var p in descriptor.Parameters)
        {
            var value = run.Request.Parameters is not null && run.Request.Parameters.TryGetValue(p.PropertyName, out var given)
                ? Convert.ToString(given, CultureInfo.InvariantCulture)
                : Convert.ToString(p.DefaultValue, CultureInfo.InvariantCulture);
            Row(sb, p.Label, value ?? "");
        }

        sb.Append("</table>");

        // 3. Performance
        sb.Append("<h2>3. Performance</h2><table><tr><th></th><th class=\"n\">Strategy</th><th class=\"n\">Buy &amp; Hold</th></tr>");
        foreach (var (label, strategy, benchmark) in RunSummary.MetricRows(run))
        {
            sb.Append("<tr><td>").Append(E(label)).Append("</td><td class=\"n\">").Append(E(strategy))
              .Append("</td><td class=\"n\">").Append(E(benchmark)).Append("</td></tr>");
        }

        sb.Append("</table>");

        // 4. Charts
        sb.Append("<h2>4. Charts</h2><div class=\"chart\"><h3>Portfolio value</h3>");
        sb.Append(SvgCharts.Line(
            "Portfolio value",
            dates,
            new[]
            {
                new ChartSeries("Strategy", "#2563eb", equity.Select(e => (double)e.Equity).ToList()),
                new ChartSeries("Buy & Hold", "#9ca3af", run.Benchmark.Equity.Select(e => (double)e.Equity).ToList())
            }));
        sb.Append("</div><div class=\"chart\"><h3>Drawdown</h3>");
        sb.Append(SvgCharts.Line(
            "Drawdown",
            dates,
            new[]
            {
                new ChartSeries("Strategy", "#2563eb", EquityAnalysis.Drawdowns(equity)),
                new ChartSeries("Buy & Hold", "#9ca3af", EquityAnalysis.Drawdowns(run.Benchmark.Equity))
            },
            percent: true));
        sb.Append("</div>");

        // 5. Orders
        var fills = run.Result.Fills;
        sb.Append("<h2>5. Orders executed (").Append(fills.Count).Append(")</h2>");
        if (fills.Count == 0)
        {
            sb.Append("<p>No orders: the strategy never triggered a signal over the period.</p>");
        }
        else
        {
            sb.Append("<table><tr><th>Date</th><th>Asset</th><th>Side</th><th class=\"n\">Quantity</th><th class=\"n\">Price</th><th class=\"n\">Fee</th><th class=\"n\">Realized gain</th></tr>");
            foreach (var fill in fills.Take(maxOrders))
            {
                sb.Append("<tr><td>").Append(fill.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                  .Append("</td><td>").Append(E(fill.Symbol))
                  .Append("</td><td>").Append(fill.Quantity > 0 ? "Buy" : "Sell")
                  .Append("</td><td class=\"n\">").Append(E(Fmt.Quantity(Math.Abs(fill.Quantity))))
                  .Append("</td><td class=\"n\">").Append(E(Fmt.Money(fill.Price)))
                  .Append("</td><td class=\"n\">").Append(E(Fmt.Money(fill.Fee)))
                  .Append("</td><td class=\"n\">").Append(fill.RealizedPnl == 0m ? "—" : E(Fmt.Money(fill.RealizedPnl)))
                  .Append("</td></tr>");
            }

            sb.Append("</table>");
            if (fills.Count > maxOrders)
            {
                sb.Append("<p class=\"muted\">Only the first ").Append(maxOrders).Append(" orders are listed.</p>");
            }
        }

        // 6. Assumptions and limitations
        sb.Append("<h2>6. Assumptions and limitations</h2><ul>")
          .Append("<li>The signal is computed at a bar's close and executed at the next bar's open: the strategy never sees the future.</li>")
          .Append("<li>Every order bears fees and slippage (see the configuration); the average position cost includes these fees.</li>")
          .Append("<li>Prices are split-adjusted but exclude dividends: returns are price returns, so they are understated for dividend-paying stocks.</li>")
          .Append("<li>No leverage (gross exposure ≤ 100%), no taxes, no market impact, liquidity assumed sufficient.</li>")
          .Append("<li>The Sharpe ratio uses a zero risk-free rate and the sample standard deviation, annualized by √252 (daily) or √52 (weekly).</li>")
          .Append("<li>A single period and a single parameter set: without out-of-sample testing, a good past result does not prove future performance.</li>")
          .Append("</ul></body></html>");

        return sb.ToString();
    }

    private static void Row(StringBuilder sb, string label, string value) =>
        sb.Append("<tr><th>").Append(E(label)).Append("</th><td>").Append(E(value)).Append("</td></tr>");

    private static string E(string text) => WebUtility.HtmlEncode(text);
}
