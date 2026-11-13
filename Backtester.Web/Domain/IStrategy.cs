namespace Backtester.Web.Domain;

/// <summary>Contrat d'une stratégie : à chaque clôture, elle renvoie les poids cibles du portefeuille.</summary>
public interface IStrategy
{
    string Name { get; }

    /// <summary>Nombre de barres nécessaires avant de pouvoir produire un signal (chauffe des indicateurs).</summary>
    int WarmupBars { get; }

    /// <summary>
    /// Appelée à la clôture de chaque barre. Le moteur exécutera les ordres correspondants
    /// à l'ouverture de la barre suivante (décision D8).
    /// </summary>
    TargetWeights OnBar(StrategyContext context);
}
