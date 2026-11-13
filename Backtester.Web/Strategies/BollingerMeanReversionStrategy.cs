using Backtester.Web.Domain;
using Backtester.Web.Indicators;

namespace Backtester.Web.Strategies;

[StrategyInfo("bollinger-reversion", "Mean reversion (Bollinger)", Order = 3,
    Description = "Buy when the close falls below the lower band. Exit when price returns to the mean (or, optionally, above the upper band as in the assignment guide).")]
public sealed class BollingerMeanReversionStrategy : SingleAssetStrategy
{
    [Param("Moving average period", Min = 2, Max = 200)]
    public int Period { get; set; } = 20;

    [Param("Number of standard deviations", Min = 0.5, Max = 5)]
    public double NumStdDev { get; set; } = 2.0;

    [Param("Exit at the mean (otherwise at the upper band)")]
    public bool ExitAtMiddle { get; set; } = true;

    public override string Name => $"Bollinger {Period} ({NumStdDev}σ)";

    public override int WarmupBars => Period;

    public override decimal[] ComputeWeights(IReadOnlyList<Bar> bars)
    {
        var closes = TechnicalIndicators.Closes(bars);
        var bands = TechnicalIndicators.Bollinger(closes, Period, NumStdDev);

        var weights = new decimal[bars.Count];
        var state = 0m;
        for (var i = 0; i < bars.Count; i++)
        {
            if (double.IsNaN(bands.Middle[i]))
            {
                weights[i] = state;
                continue;
            }

            if (state == 0m)
            {
                if (closes[i] < bands.Lower[i])
                {
                    state = 1m;
                }
            }
            else if (ExitAtMiddle ? closes[i] >= bands.Middle[i] : closes[i] > bands.Upper[i])
            {
                state = 0m;
            }

            weights[i] = state;
        }

        return weights;
    }
}
