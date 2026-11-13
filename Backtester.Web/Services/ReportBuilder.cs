using System.Globalization;
using System.Net;
using System.Text;
using Backtester.Web.Components.Charts;
using Backtester.Web.Domain;
using Backtester.Web.Strategies;

namespace Backtester.Web.Services;

/// <summary>Génère un rapport HTML autonome (styles et graphiques intégrés), imprimable en PDF depuis le navigateur.</summary>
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
        sb.Append("<!DOCTYPE html><html lang=\"fr\"><head><meta charset=\"utf-8\"><title>Rapport de backtest — ")
          .Append(E(run.Result.StrategyName)).Append("</title><style>").Append(Css).Append("</style></head><body>");

        sb.Append("<h1>Rapport de backtest</h1>");
        sb.Append("<p class=\"muted\">Généré le ").Append(generatedAt.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)).Append("</p>");

        // 1. Résumé
        sb.Append("<h2>1. Résumé</h2><p>")
          .Append(E($"Sur la période du {dates[0]:yyyy-MM-dd} au {dates[^1]:yyyy-MM-dd} ({dates.Count} barres {(daily ? "journalières" : "hebdomadaires")}), " +
                    $"la stratégie « {run.Result.StrategyName} » sur {string.Join(" / ", run.Symbols)} a obtenu un rendement cumulé de {Fmt.Percent(m.TotalReturn)}, " +
                    $"contre {Fmt.Percent(b.TotalReturn)} pour un simple Buy & Hold. Son drawdown maximal est de {Fmt.Percent(m.MaxDrawdown)} " +
                    $"(Buy & Hold : {Fmt.Percent(b.MaxDrawdown)}) et son ratio de Sharpe de {Fmt.Number(m.Sharpe)} (Buy & Hold : {Fmt.Number(b.Sharpe)})."))
          .Append("</p>");

        // 2. Configuration
        sb.Append("<h2>2. Configuration</h2><table>");
        Row(sb, "Stratégie", $"{descriptor.DisplayName} — {run.Result.StrategyName}");
        Row(sb, "Description", descriptor.Description);
        Row(sb, "Actif(s)", string.Join(" / ", run.Symbols));
        Row(sb, "Fréquence", daily ? "Journalière" : "Hebdomadaire");
        Row(sb, "Période analysée", $"{dates[0]:yyyy-MM-dd} → {dates[^1]:yyyy-MM-dd}");
        Row(sb, "Capital de départ", Fmt.Money(settings.InitialCapital));
        Row(sb, "Frais / slippage", $"{settings.FeeBps.ToString(CultureInfo.InvariantCulture)} bps / {settings.SlippageBps.ToString(CultureInfo.InvariantCulture)} bps par ordre");
        foreach (var p in descriptor.Parameters)
        {
            var value = run.Request.Parameters is not null && run.Request.Parameters.TryGetValue(p.PropertyName, out var given)
                ? Convert.ToString(given, CultureInfo.InvariantCulture)
                : Convert.ToString(p.DefaultValue, CultureInfo.InvariantCulture);
            Row(sb, p.Label, value ?? "");
        }

        sb.Append("</table>");

        // 3. Performance
        sb.Append("<h2>3. Performance</h2><table><tr><th></th><th class=\"n\">Stratégie</th><th class=\"n\">Buy &amp; Hold</th></tr>");
        foreach (var (label, strategy, benchmark) in RunSummary.MetricRows(run))
        {
            sb.Append("<tr><td>").Append(E(label)).Append("</td><td class=\"n\">").Append(E(strategy))
              .Append("</td><td class=\"n\">").Append(E(benchmark)).Append("</td></tr>");
        }

        sb.Append("</table>");

        // 4. Graphiques
        sb.Append("<h2>4. Graphiques</h2><div class=\"chart\"><h3>Valeur du portefeuille</h3>");
        sb.Append(SvgCharts.Line(
            "Valeur du portefeuille",
            dates,
            new[]
            {
                new ChartSeries("Stratégie", "#2563eb", equity.Select(e => (double)e.Equity).ToList()),
                new ChartSeries("Buy & Hold", "#9ca3af", run.Benchmark.Equity.Select(e => (double)e.Equity).ToList())
            }));
        sb.Append("</div><div class=\"chart\"><h3>Drawdown</h3>");
        sb.Append(SvgCharts.Line(
            "Drawdown",
            dates,
            new[]
            {
                new ChartSeries("Stratégie", "#2563eb", EquityAnalysis.Drawdowns(equity)),
                new ChartSeries("Buy & Hold", "#9ca3af", EquityAnalysis.Drawdowns(run.Benchmark.Equity))
            },
            percent: true));
        sb.Append("</div>");

        // 5. Ordres
        var fills = run.Result.Fills;
        sb.Append("<h2>5. Ordres exécutés (").Append(fills.Count).Append(")</h2>");
        if (fills.Count == 0)
        {
            sb.Append("<p>Aucun ordre : la stratégie n'a déclenché aucun signal sur la période.</p>");
        }
        else
        {
            sb.Append("<table><tr><th>Date</th><th>Actif</th><th>Sens</th><th class=\"n\">Quantité</th><th class=\"n\">Prix</th><th class=\"n\">Frais</th><th class=\"n\">Gain réalisé</th></tr>");
            foreach (var fill in fills.Take(maxOrders))
            {
                sb.Append("<tr><td>").Append(fill.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                  .Append("</td><td>").Append(E(fill.Symbol))
                  .Append("</td><td>").Append(fill.Quantity > 0 ? "Achat" : "Vente")
                  .Append("</td><td class=\"n\">").Append(E(Fmt.Quantity(Math.Abs(fill.Quantity))))
                  .Append("</td><td class=\"n\">").Append(E(Fmt.Money(fill.Price)))
                  .Append("</td><td class=\"n\">").Append(E(Fmt.Money(fill.Fee)))
                  .Append("</td><td class=\"n\">").Append(fill.RealizedPnl == 0m ? "—" : E(Fmt.Money(fill.RealizedPnl)))
                  .Append("</td></tr>");
            }

            sb.Append("</table>");
            if (fills.Count > maxOrders)
            {
                sb.Append("<p class=\"muted\">Seuls les ").Append(maxOrders).Append(" premiers ordres sont listés.</p>");
            }
        }

        // 6. Hypothèses et limites
        sb.Append("<h2>6. Hypothèses et limites</h2><ul>")
          .Append("<li>Le signal est calculé à la clôture d'une barre et exécuté à l'ouverture de la suivante : la stratégie ne voit jamais le futur.</li>")
          .Append("<li>Chaque ordre supporte des frais et un slippage (voir la configuration) ; la position moyenne intègre ces frais.</li>")
          .Append("<li>Les prix sont ajustés des splits mais sans dividendes : les rendements sont des rendements « prix », donc sous-estimés pour les actions qui distribuent.</li>")
          .Append("<li>Pas de levier (exposition brute ≤ 100 %), pas de taxes, pas d'impact de marché, liquidité supposée suffisante.</li>")
          .Append("<li>Le ratio de Sharpe utilise un taux sans risque nul et l'écart-type d'échantillon, annualisé par √252 (journalier) ou √52 (hebdomadaire).</li>")
          .Append("<li>Une seule période et un seul jeu de paramètres : sans test hors échantillon, un bon résultat passé ne prouve pas une performance future.</li>")
          .Append("</ul></body></html>");

        return sb.ToString();
    }

    private static void Row(StringBuilder sb, string label, string value) =>
        sb.Append("<tr><th>").Append(E(label)).Append("</th><td>").Append(E(value)).Append("</td></tr>");

    private static string E(string text) => WebUtility.HtmlEncode(text);
}
