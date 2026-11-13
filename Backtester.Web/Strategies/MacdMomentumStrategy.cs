using Backtester.Web.Domain;
using Backtester.Web.Indicators;

namespace Backtester.Web.Strategies;

[StrategyInfo("macd-momentum", "Momentum (MACD)", Order = 4,
    Description = "Achat quand la ligne MACD (EMA rapide − EMA lente) croise sa ligne de signal à la hausse, sortie au croisement à la baisse.")]
public sealed class MacdMomentumStrategy : SingleAssetStrategy
{
    [Param("EMA rapide", Min = 2, Max = 100)]
    public int FastPeriod { get; set; } = 12;

    [Param("EMA lente", Min = 3, Max = 200)]
    public int SlowPeriod { get; set; } = 26;

    [Param("Ligne de signal (EMA du MACD)", Min = 2, Max = 100)]
    public int SignalPeriod { get; set; } = 9;

    public override string Name => $"MACD {FastPeriod}/{SlowPeriod}/{SignalPeriod}";

    public override int WarmupBars => SlowPeriod + SignalPeriod;

    public override decimal[] ComputeWeights(IReadOnlyList<Bar> bars)
    {
        if (FastPeriod >= SlowPeriod)
        {
            throw new InvalidOperationException("L'EMA rapide doit être inférieure à l'EMA lente.");
        }

        var macd = TechnicalIndicators.Macd(TechnicalIndicators.Closes(bars), FastPeriod, SlowPeriod, SignalPeriod);

        var weights = new decimal[bars.Count];
        var state = 0m;
        for (var i = 1; i < bars.Count; i++)
        {
            if (double.IsNaN(macd.Signal[i - 1]))
            {
                weights[i] = state;
                continue;
            }

            var previousGap = macd.Macd[i - 1] - macd.Signal[i - 1];
            var gap = macd.Macd[i] - macd.Signal[i];
            if (previousGap <= 0 && gap > 0)
            {
                state = 1m;
            }
            else if (previousGap >= 0 && gap < 0)
            {
                state = 0m;
            }

            weights[i] = state;
        }

        return weights;
    }
}
