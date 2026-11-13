namespace Backtester.Web.Domain;

/// <summary>Série de barres d'un symbole, triées par date croissante, sans date en double.</summary>
public sealed class PriceSeries
{
    public PriceSeries(string symbol, Timeframe timeframe, IEnumerable<Bar> bars)
    {
        if (string.IsNullOrWhiteSpace(symbol))
        {
            throw new ArgumentException("Le symbole est obligatoire.", nameof(symbol));
        }

        ArgumentNullException.ThrowIfNull(bars);

        // Twelve Data renvoie les barres de la plus récente à la plus ancienne : on trie ici, une fois pour toutes.
        var sorted = bars.OrderBy(b => b.Date).ToList();
        for (var i = 1; i < sorted.Count; i++)
        {
            if (sorted[i].Date == sorted[i - 1].Date)
            {
                throw new ArgumentException($"Date en double : {sorted[i].Date}.", nameof(bars));
            }
        }

        Symbol = symbol.Trim().ToUpperInvariant();
        Timeframe = timeframe;
        Bars = sorted;
    }

    public string Symbol { get; }

    public Timeframe Timeframe { get; }

    public IReadOnlyList<Bar> Bars { get; }

    public int Count => Bars.Count;
}
