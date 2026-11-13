using Backtester.Web.Domain;
using Backtester.Web.Indicators;

namespace Backtester.Web.Strategies;

[StrategyInfo("donchian-breakout", "Breakout (Donchian channel)", Order = 5,
    Description = "Buy when the close exceeds the highest high of the previous N bars (resistance); exit when it falls below the lowest low of the previous M bars (support).")]
public sealed class DonchianBreakoutStrategy : SingleAssetStrategy
{
    [Param("Entry period (resistance)", Min = 2, Max = 250)]
    public int EntryPeriod { get; set; } = 20;

    [Param("Exit period (support)", Min = 2, Max = 250)]
    public int ExitPeriod { get; set; } = 10;

    public override string Name => $"Donchian Breakout {EntryPeriod}/{ExitPeriod}";

    public override int WarmupBars => Math.Max(EntryPeriod, ExitPeriod) + 1;

    public override decimal[] ComputeWeights(IReadOnlyList<Bar> bars)
    {
        var closes = TechnicalIndicators.Closes(bars);
        var resistance = TechnicalIndicators.HighestPrevious(TechnicalIndicators.Highs(bars), EntryPeriod);
        var support = TechnicalIndicators.LowestPrevious(TechnicalIndicators.Lows(bars), ExitPeriod);

        var weights = new decimal[bars.Count];
        var state = 0m;
        for (var i = 0; i < bars.Count; i++)
        {
            if (state == 0m)
            {
                if (!double.IsNaN(resistance[i]) && closes[i] > resistance[i])
                {
                    state = 1m;
                }
            }
            else if (!double.IsNaN(support[i]) && closes[i] < support[i])
            {
                state = 0m;
            }

            weights[i] = state;
        }

        return weights;
    }
}
