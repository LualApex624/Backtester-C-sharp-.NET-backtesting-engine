using Backtester.Tests.Strategies;
using Backtester.Web.Domain;
using Backtester.Web.Engine;
using Backtester.Web.Services;

namespace Backtester.Tests.Services;

public class ReportBuilderTests
{
    private static async Task<BacktestRun> SampleRun(string strategyId = "sma-crossover")
    {
        var service = new BacktestService(
            new StubMarketDataProvider()
                .Add("AAA", StrategyTestData.SineBars(300))
                .Add("BBB", StrategyTestData.SineBars(300, phase: 1.5)));
        var parameters = new Dictionary<string, object> { ["ShortPeriod"] = "21", ["LongPeriod"] = "88" };
        var request = new BacktestRequest(
            strategyId,
            new[] { "AAA", "BBB" },
            Timeframe.Daily,
            null,
            null,
            strategyId == "sma-crossover" ? parameters : null,
            new BacktestSettings());
        return await service.RunAsync(request);
    }

    [Fact]
    public async Task Report_is_a_standalone_html_page_with_charts_and_metrics()
    {
        var html = ReportBuilder.Build(await SampleRun(), new DateTime(2026, 11, 13, 17, 0, 0));

        Assert.StartsWith("<!DOCTYPE html>", html);
        Assert.Contains("<style>", html);
        Assert.Equal(2, html.Split("<svg ").Length - 1);       // courbe d'équité + drawdown
        Assert.Contains("Ratio de Sharpe", html);
        Assert.Contains("Buy &amp; Hold", html);
        Assert.DoesNotContain("<script", html);
        Assert.DoesNotContain("http://", html.Replace("http://www.w3.org/2000/svg", ""));   // aucune ressource externe
    }

    [Fact]
    public async Task Report_shows_the_parameters_that_were_used()
    {
        var html = ReportBuilder.Build(await SampleRun(), DateTime.Now);

        Assert.Contains("Croisement SMA 21/88", html);
        Assert.Contains("<td>21</td>", html);
        Assert.Contains("<td>88</td>", html);
        Assert.Contains("AAA", html);
    }

    [Fact]
    public async Task Report_lists_orders_and_limits_them()
    {
        var run = await SampleRun("ratio-trading");

        var html = ReportBuilder.Build(run, DateTime.Now, maxOrders: 1);

        if (run.Result.Fills.Count > 1)
        {
            Assert.Contains("Seuls les 1 premiers ordres", html);
        }

        Assert.Contains("Hypothèses et limites", html);
    }
}
