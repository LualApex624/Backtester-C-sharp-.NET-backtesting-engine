using Backtester.Web.Domain;
using Backtester.Web.Indicators;

namespace Backtester.Web.Strategies;

[StrategyInfo("bollinger-reversion", "Retour à la moyenne (Bollinger)", Order = 3,
    Description = "Achat quand la clôture passe sous la bande basse. Sortie au retour à la moyenne (ou, en option, au-dessus de la bande haute comme dans le guide du sujet).")]
public sealed class BollingerMeanReversionStrategy : SingleAssetStrategy
{
    [Param("Période de la moyenne", Min = 2, Max = 200)]
    public int Period { get; set; } = 20;

    [Param("Nombre d'écarts-types", Min = 0.5, Max = 5)]
    public double NumStdDev { get; set; } = 2.0;

    [Param("Sortie à la moyenne (sinon à la bande haute)")]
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
