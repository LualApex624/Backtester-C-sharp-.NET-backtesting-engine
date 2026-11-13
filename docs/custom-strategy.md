# Créer sa propre stratégie

Une stratégie est une classe C# placée dans `Backtester.Web/Strategies/`. Elle apparaît automatiquement dans l'application
(catalogue par réflexion) avec un formulaire généré à partir de ses paramètres.

## Principe

À chaque clôture, l'application appelle `ComputeWeights` avec l'historique visible. Tu renvoies, **pour chaque barre**, le poids
cible du portefeuille sur l'actif : `1` = 100 % investi, `0` = à plat, `-1` = 100 % vendu à découvert. Le poids de la barre `i`
ne doit utiliser que les barres `0…i` : ne regarde jamais en avant. Les ordres sont exécutés à l'ouverture de la barre suivante.

## Gabarit

```csharp
using Backtester.Web.Domain;
using Backtester.Web.Indicators;

namespace Backtester.Web.Strategies;

[StrategyInfo("ma-strategie", "Ma stratégie", Order = 100,
    Description = "Long quand la clôture est au-dessus de sa moyenne mobile.")]
public sealed class MaStrategie : SingleAssetStrategy
{
    [Param("Période de la moyenne", Min = 2, Max = 200)]
    public int Period { get; set; } = 20;

    public override string Name => $"Ma stratégie ({Period})";

    public override int WarmupBars => Period;

    public override decimal[] ComputeWeights(IReadOnlyList<Bar> bars)
    {
        var closes = TechnicalIndicators.Closes(bars);
        var sma = TechnicalIndicators.Sma(closes, Period);

        var weights = new decimal[bars.Count];
        for (var i = 0; i < bars.Count; i++)
        {
            weights[i] = !double.IsNaN(sma[i]) && closes[i] > sma[i] ? 1m : 0m;
        }

        return weights;
    }
}
```

## Indicateurs disponibles

`TechnicalIndicators` : `Sma`, `Ema`, `Rsi`, `Macd`, `Bollinger`, `RollingStd`, `RollingZScore`, `HighestPrevious`,
`LowestPrevious`, `LogRatio`. Les valeurs de la période de chauffe valent `NaN`.

## Stratégies à deux actifs

Implémenter `IStrategy` et `ISymbolBound` directement, comme `RatioTradingStrategy` (voir ce fichier) : `OnBar` renvoie un poids par actif.
La somme des valeurs absolues des poids ne doit pas dépasser 100 % (pas de levier).
