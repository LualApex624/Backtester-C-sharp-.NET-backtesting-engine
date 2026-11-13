using Backtester.Web.Domain;
using Backtester.Web.Indicators;

namespace Backtester.Web.Strategies;

[StrategyInfo("donchian-breakout", "Breakout (canal de Donchian)", Order = 5,
    Description = "Achat quand la clôture dépasse le plus haut des N barres précédentes (résistance), sortie quand elle passe sous le plus bas des M barres précédentes (support).")]
public sealed class DonchianBreakoutStrategy : SingleAssetStrategy
{
    [Param("Période d'entrée (résistance)", Min = 2, Max = 250)]
    public int EntryPeriod { get; set; } = 20;

    [Param("Période de sortie (support)", Min = 2, Max = 250)]
    public int ExitPeriod { get; set; } = 10;

    public override string Name => $"Breakout Donchian {EntryPeriod}/{ExitPeriod}";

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
