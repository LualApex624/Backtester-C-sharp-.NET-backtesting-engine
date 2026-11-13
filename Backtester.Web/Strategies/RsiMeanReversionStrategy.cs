using Backtester.Web.Domain;
using Backtester.Web.Indicators;

namespace Backtester.Web.Strategies;

[StrategyInfo("rsi-reversion", "Mean reversion (RSI)", Order = 2,
    Description = "Buy when the RSI falls below the oversold threshold; exit when it rises above the overbought threshold. Between the two thresholds, the position is kept.")]
public sealed class RsiMeanReversionStrategy : SingleAssetStrategy
{
    [Param("RSI period", Min = 2, Max = 100)]
    public int Period { get; set; } = 14;

    [Param("Oversold threshold (buy)", Min = 1, Max = 49)]
    public double Oversold { get; set; } = 30;

    [Param("Overbought threshold (exit)", Min = 51, Max = 99)]
    public double Overbought { get; set; } = 70;

    public override string Name => $"RSI {Period} ({Oversold}/{Overbought})";

    public override int WarmupBars => Period + 1;

    public override decimal[] ComputeWeights(IReadOnlyList<Bar> bars)
    {
        if (Oversold >= Overbought)
        {
            throw new InvalidOperationException("The oversold threshold must be below the overbought threshold.");
        }

        var rsi = TechnicalIndicators.Rsi(TechnicalIndicators.Closes(bars), Period);

        var weights = new decimal[bars.Count];
        var state = 0m;
        for (var i = 0; i < bars.Count; i++)
        {
            if (!double.IsNaN(rsi[i]))
            {
                if (rsi[i] < Oversold)
                {
                    state = 1m;
                }
                else if (rsi[i] > Overbought)
                {
                    state = 0m;
                }
            }

            weights[i] = state;
        }

        return weights;
    }
}
