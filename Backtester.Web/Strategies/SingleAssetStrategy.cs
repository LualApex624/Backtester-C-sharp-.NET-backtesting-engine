using Backtester.Web.Domain;

namespace Backtester.Web.Strategies;

/// <summary>Une stratégie qui doit connaître les symboles qu'elle négocie.</summary>
public interface ISymbolBound
{
    void Bind(IReadOnlyList<string> symbols);
}

/// <summary>
/// Base des stratégies sur un seul actif. Une stratégie ne garde AUCUN état entre deux appels : à chaque clôture,
/// <see cref="ComputeWeights"/> recalcule le poids cible de chaque barre de l'historique visible
/// (le poids de la barre i n'utilise que les barres ≤ i) et on retient le dernier. C'est simple, testable
/// et sans look-ahead par construction.
/// </summary>
public abstract class SingleAssetStrategy : IStrategy, ISymbolBound
{
    /// <summary>Symbole négocié ; par défaut, le premier symbole du marché.</summary>
    public string? Symbol { get; set; }

    public abstract string Name { get; }

    public abstract int WarmupBars { get; }

    /// <summary>Poids cible pour chaque barre de <paramref name="bars"/> (même longueur). Le poids i n'utilise que les barres ≤ i.</summary>
    public abstract decimal[] ComputeWeights(IReadOnlyList<Bar> bars);

    public TargetWeights OnBar(StrategyContext context)
    {
        var symbol = Symbol ?? context.Symbols.First();
        var weights = ComputeWeights(context.History(symbol));
        return new TargetWeights().Set(symbol, weights[weights.Length - 1]);
    }

    public void Bind(IReadOnlyList<string> symbols)
    {
        Symbol = symbols[0];
    }
}
