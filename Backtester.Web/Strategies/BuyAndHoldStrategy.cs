using Backtester.Web.Domain;

namespace Backtester.Web.Strategies;

[StrategyInfo("buy-and-hold", "Buy & Hold (benchmark)", Order = 7,
    Description = "Buys on the first day and holds: serves as a benchmark to judge the other strategies.")]
public sealed class BuyAndHoldStrategy : SingleAssetStrategy
{
    public override string Name => "Buy & Hold";

    public override int WarmupBars => 1;

    public override decimal[] ComputeWeights(IReadOnlyList<Bar> bars)
    {
        var weights = new decimal[bars.Count];
        Array.Fill(weights, 1m);
        return weights;
    }
}
