using Backtester.Web.Domain;
using Backtester.Web.Indicators;

namespace Backtester.Web.Strategies;

[StrategyInfo("rsi-reversion", "Retour à la moyenne (RSI)", Order = 2,
    Description = "Achat quand le RSI passe sous le seuil de survente, sortie quand il dépasse le seuil de surachat. Entre les deux seuils, on garde la position.")]
public sealed class RsiMeanReversionStrategy : SingleAssetStrategy
{
    [Param("Période RSI", Min = 2, Max = 100)]
    public int Period { get; set; } = 14;

    [Param("Seuil de survente (achat)", Min = 1, Max = 49)]
    public double Oversold { get; set; } = 30;

    [Param("Seuil de surachat (sortie)", Min = 51, Max = 99)]
    public double Overbought { get; set; } = 70;

    public override string Name => $"RSI {Period} ({Oversold}/{Overbought})";

    public override int WarmupBars => Period + 1;

    public override decimal[] ComputeWeights(IReadOnlyList<Bar> bars)
    {
        if (Oversold >= Overbought)
        {
            throw new InvalidOperationException("Le seuil de survente doit être inférieur au seuil de surachat.");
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
