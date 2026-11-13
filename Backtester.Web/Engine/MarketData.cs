using Backtester.Web.Domain;

namespace Backtester.Web.Engine;

/// <summary>
/// Plusieurs séries alignées sur les dates communes à toutes (jointure interne) :
/// à l'index i, toutes les barres ont la même date.
/// </summary>
public sealed class MarketData
{
    private readonly Dictionary<string, Bar[]> _bars;

    public MarketData(IEnumerable<PriceSeries> series)
    {
        ArgumentNullException.ThrowIfNull(series);
        var list = series.ToList();

        if (list.Count == 0)
        {
            throw new ArgumentException("Au moins une série est nécessaire.", nameof(series));
        }

        if (list.Select(s => s.Timeframe).Distinct().Count() > 1)
        {
            throw new ArgumentException("Toutes les séries doivent avoir la même périodicité.", nameof(series));
        }

        if (list.Select(s => s.Symbol).Distinct().Count() != list.Count)
        {
            throw new ArgumentException("Symbole en double.", nameof(series));
        }

        var common = list[0].Bars.Select(b => b.Date).ToHashSet();
        foreach (var other in list.Skip(1))
        {
            common.IntersectWith(other.Bars.Select(b => b.Date));
        }

        Dates = common.OrderBy(d => d).ToArray();
        if (Dates.Count < 2)
        {
            throw new ArgumentException("Pas assez de dates communes (2 minimum).", nameof(series));
        }

        // Les barres d'une PriceSeries sont déjà triées par date croissante.
        _bars = list.ToDictionary(s => s.Symbol, s => s.Bars.Where(b => common.Contains(b.Date)).ToArray());
        Symbols = list.Select(s => s.Symbol).ToList();
        Timeframe = list[0].Timeframe;
    }

    public IReadOnlyList<DateOnly> Dates { get; }

    public IReadOnlyList<string> Symbols { get; }

    public Timeframe Timeframe { get; }

    public int Count => Dates.Count;

    public Bar BarAt(string symbol, int index) => _bars[symbol][index];

    /// <summary>Ce que la stratégie voit à la clôture de la barre <paramref name="index"/> : le passé, barre courante incluse.</summary>
    public StrategyContext CreateContext(int index)
    {
        var histories = _bars.ToDictionary(kv => kv.Key, kv => new BarHistory(kv.Value, index + 1));
        return new StrategyContext(Dates[index], histories);
    }
}
