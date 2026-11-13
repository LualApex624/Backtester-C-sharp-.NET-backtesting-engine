using Backtester.Web.Domain;

namespace Backtester.Web.Engine;

/// <summary>
/// Several series aligned on the dates common to all of them (inner join):
/// at index i, every bar has the same date.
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
            throw new ArgumentException("At least one series is required.", nameof(series));
        }

        if (list.Select(s => s.Timeframe).Distinct().Count() > 1)
        {
            throw new ArgumentException("All series must have the same frequency.", nameof(series));
        }

        if (list.Select(s => s.Symbol).Distinct().Count() != list.Count)
        {
            throw new ArgumentException("Duplicate symbol.", nameof(series));
        }

        var common = list[0].Bars.Select(b => b.Date).ToHashSet();
        foreach (var other in list.Skip(1))
        {
            common.IntersectWith(other.Bars.Select(b => b.Date));
        }

        Dates = common.OrderBy(d => d).ToArray();
        if (Dates.Count < 2)
        {
            throw new ArgumentException("Not enough common dates (2 minimum).", nameof(series));
        }

        // A PriceSeries' bars are already sorted by ascending date.
        _bars = list.ToDictionary(s => s.Symbol, s => s.Bars.Where(b => common.Contains(b.Date)).ToArray());
        Symbols = list.Select(s => s.Symbol).ToList();
        Timeframe = list[0].Timeframe;
    }

    public IReadOnlyList<DateOnly> Dates { get; }

    public IReadOnlyList<string> Symbols { get; }

    public Timeframe Timeframe { get; }

    public int Count => Dates.Count;

    public Bar BarAt(string symbol, int index) => _bars[symbol][index];

    /// <summary>What the strategy sees at the close of bar <paramref name="index"/>: the past, current bar included.</summary>
    public StrategyContext CreateContext(int index)
    {
        var histories = _bars.ToDictionary(kv => kv.Key, kv => new BarHistory(kv.Value, index + 1));
        return new StrategyContext(Dates[index], histories);
    }
}
