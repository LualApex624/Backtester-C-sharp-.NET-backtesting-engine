using System.Collections;

namespace Backtester.Web.Domain;

/// <summary>
/// Read-only view of the first <c>visibleCount</c> bars of a series.
/// This is the anti look-ahead mechanism: a strategy can only read the past,
/// and any attempt to access a future bar throws an exception.
/// </summary>
public sealed class BarHistory : IReadOnlyList<Bar>
{
    private readonly IReadOnlyList<Bar> _all;

    public BarHistory(IReadOnlyList<Bar> all, int visibleCount)
    {
        ArgumentNullException.ThrowIfNull(all);
        if (visibleCount < 0 || visibleCount > all.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(visibleCount), "Invalid number of visible bars.");
        }

        _all = all;
        Count = visibleCount;
    }

    public int Count { get; }

    public Bar this[int index] =>
        (uint)index < (uint)Count
            ? _all[index]
            : throw new ArgumentOutOfRangeException(nameof(index), "Future bar: access forbidden (look-ahead).");

    /// <summary>Last visible bar (the current bar).</summary>
    public Bar Last => this[Count - 1];

    public IEnumerator<Bar> GetEnumerator()
    {
        for (var i = 0; i < Count; i++)
        {
            yield return _all[i];
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
