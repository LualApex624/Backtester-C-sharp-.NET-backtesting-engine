using Backtester.Web.Domain;
using Backtester.Web.Indicators;

namespace Backtester.Web.Strategies;

[StrategyInfo("sma-crossover", "Croisement de moyennes mobiles", Order = 1,
    Description = "Achat au croisement haussier de la moyenne courte au-dessus de la longue (golden cross), sortie au croisement baissier (death cross).")]
public sealed class SmaCrossoverStrategy : SingleAssetStrategy
{
    [Param("Période courte", Min = 2, Max = 200)]
    public int ShortPeriod { get; set; } = 50;

    [Param("Période longue", Min = 3, Max = 400)]
    public int LongPeriod { get; set; } = 200;

    public override string Name => $"Croisement SMA {ShortPeriod}/{LongPeriod}";

    public override int WarmupBars => LongPeriod + 1;

    public override decimal[] ComputeWeights(IReadOnlyList<Bar> bars)
    {
        if (ShortPeriod >= LongPeriod)
        {
            throw new InvalidOperationException("La période courte doit être inférieure à la période longue.");
        }

        var closes = TechnicalIndicators.Closes(bars);
        var shortSma = TechnicalIndicators.Sma(closes, ShortPeriod);
        var longSma = TechnicalIndicators.Sma(closes, LongPeriod);

        var weights = new decimal[bars.Count];
        var state = 0m;
        for (var i = 1; i < bars.Count; i++)
        {
            if (double.IsNaN(longSma[i - 1]))
            {
                weights[i] = state;
                continue;
            }

            if (shortSma[i - 1] <= longSma[i - 1] && shortSma[i] > longSma[i])
            {
                state = 1m;
            }
            else if (shortSma[i - 1] >= longSma[i - 1] && shortSma[i] < longSma[i])
            {
                state = 0m;
            }

            weights[i] = state;
        }

        return weights;
    }
}
