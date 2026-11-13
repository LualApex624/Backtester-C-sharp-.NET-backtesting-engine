using Backtester.Web.Domain;

namespace Backtester.Web.Strategies;

[StrategyInfo("buy-and-hold", "Buy & Hold (référence)", Order = 7,
    Description = "Achète au premier jour et conserve : sert de benchmark pour juger les autres stratégies.")]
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
