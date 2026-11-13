using Backtester.Web.Domain;
using Backtester.Web.Indicators;

namespace Backtester.Web.Strategies;

[StrategyInfo("sma-crossover", "Moving average crossover", Order = 1,
    Description = "Buy when the short average crosses above the long one (golden cross); exit on the opposite cross (death cross).")]
public sealed class SmaCrossoverStrategy : SingleAssetStrategy
{
    [Param("Short period", Min = 2, Max = 200)]
    public int ShortPeriod { get; set; } = 50;

    [Param("Long period", Min = 3, Max = 400)]
    public int LongPeriod { get; set; } = 200;

    public override string Name => $"SMA Crossover {ShortPeriod}/{LongPeriod}";

    public override int WarmupBars => LongPeriod + 1;

    public override decimal[] ComputeWeights(IReadOnlyList<Bar> bars)
    {
        if (ShortPeriod >= LongPeriod)
        {
            throw new InvalidOperationException("The short period must be smaller than the long period.");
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
