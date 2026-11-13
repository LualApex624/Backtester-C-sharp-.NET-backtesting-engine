namespace Backtester.Web.Domain;

/// <summary>Ce qu'une stratégie voit à la clôture d'une barre : l'historique de chaque symbole, jusqu'à la barre courante incluse.</summary>
public sealed class StrategyContext
{
    private readonly Dictionary<string, BarHistory> _histories;

    public StrategyContext(DateOnly date, IReadOnlyDictionary<string, BarHistory> histories)
    {
        ArgumentNullException.ThrowIfNull(histories);
        Date = date;
        _histories = new Dictionary<string, BarHistory>(histories, StringComparer.OrdinalIgnoreCase);
    }

    public DateOnly Date { get; }

    public IEnumerable<string> Symbols => _histories.Keys;

    public BarHistory History(string symbol) =>
        _histories.TryGetValue(symbol.Trim(), out var history)
            ? history
            : throw new KeyNotFoundException($"Symbole inconnu dans le contexte : {symbol}.");
}
