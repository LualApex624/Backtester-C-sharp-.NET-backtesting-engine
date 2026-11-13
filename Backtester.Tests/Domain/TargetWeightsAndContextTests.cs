using Backtester.Web.Domain;

namespace Backtester.Tests.Domain;

public class TargetWeightsAndContextTests
{
    [Fact]
    public void Unknown_symbol_has_zero_weight()
    {
        Assert.Equal(0m, new TargetWeights().Get("AAPL"));
    }

    [Fact]
    public void Weights_are_case_insensitive_and_can_be_negative()
    {
        var weights = new TargetWeights().Set("ko", 0.5m).Set("PEP", -0.5m);

        Assert.Equal(0.5m, weights.Get("KO"));
        Assert.Equal(-0.5m, weights.Get("pep"));
    }

    [Fact]
    public void Context_returns_history_case_insensitively()
    {
        var history = new BarHistory(TestData.Bars(4), visibleCount: 4);
        var context = new StrategyContext(
            new DateOnly(2026, 1, 8),
            new Dictionary<string, BarHistory> { ["AAPL"] = history });

        Assert.Same(history, context.History("aapl"));
    }

    [Fact]
    public void Context_rejects_unknown_symbol()
    {
        var context = new StrategyContext(new DateOnly(2026, 1, 8), new Dictionary<string, BarHistory>());

        Assert.Throws<KeyNotFoundException>(() => context.History("MSFT"));
    }
}
