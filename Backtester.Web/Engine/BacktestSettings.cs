namespace Backtester.Web.Engine;

/// <summary>Paramètres d'un backtest (décision D9). 1 bp (point de base) = 0,01 %.</summary>
public sealed record BacktestSettings
{
    /// <summary>Capital de départ.</summary>
    public decimal InitialCapital { get; init; } = 10_000m;

    /// <summary>Commission, en bps du montant échangé.</summary>
    public decimal FeeBps { get; init; } = 5m;

    /// <summary>Slippage, en bps : on achète un peu plus cher et on vend un peu moins cher que l'ouverture.</summary>
    public decimal SlippageBps { get; init; } = 5m;

    /// <summary>Somme maximale des |poids| (1 = 100 % : pas de levier).</summary>
    public decimal MaxGrossExposure { get; init; } = 1m;
}
