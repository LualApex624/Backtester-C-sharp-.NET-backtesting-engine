namespace Backtester.Web.Engine;

/// <summary>Valeur du portefeuille à la clôture d'une barre.</summary>
public sealed record EquityPoint(DateOnly Date, decimal Equity);

/// <summary>
/// Une exécution. <c>Quantity</c> est signée (achat &gt; 0, vente &lt; 0). <c>RealizedPnl</c> vaut 0 pour une
/// exécution qui ouvre ou augmente une position ; sinon c'est le gain réalisé, frais inclus.
/// </summary>
public sealed record Fill(DateOnly Date, string Symbol, decimal Quantity, decimal Price, decimal Fee, decimal RealizedPnl);

/// <summary>Résultat d'un backtest : courbe d'équité (une valeur par barre) et journal des exécutions.</summary>
public sealed record BacktestResult(
    string StrategyName,
    BacktestSettings Settings,
    IReadOnlyList<EquityPoint> Equity,
    IReadOnlyList<Fill> Fills)
{
    public decimal InitialCapital => Settings.InitialCapital;

    public decimal FinalEquity => Equity[Equity.Count - 1].Equity;
}
