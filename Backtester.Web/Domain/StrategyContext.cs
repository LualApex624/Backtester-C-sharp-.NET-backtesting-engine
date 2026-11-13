namespace Backtester.Web.Domain;

/// <summary>What a strategy sees at a bar's close: the history of each symbol, up to and including the current bar.</summary>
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
            : throw new KeyNotFoundException($"Unknown symbol in context: {symbol}.");
}
