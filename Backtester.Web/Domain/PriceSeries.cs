namespace Backtester.Web.Domain;

/// <summary>Bars of one symbol, sorted by ascending date, with no duplicate dates.</summary>
public sealed class PriceSeries
{
    public PriceSeries(string symbol, Timeframe timeframe, IEnumerable<Bar> bars)
    {
        if (string.IsNullOrWhiteSpace(symbol))
        {
            throw new ArgumentException("The symbol is required.", nameof(symbol));
        }

        ArgumentNullException.ThrowIfNull(bars);

        // Twelve Data returns bars from newest to oldest: we sort once, here.
        var sorted = bars.OrderBy(b => b.Date).ToList();
        for (var i = 1; i < sorted.Count; i++)
        {
            if (sorted[i].Date == sorted[i - 1].Date)
            {
                throw new ArgumentException($"Duplicate date: {sorted[i].Date}.", nameof(bars));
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
