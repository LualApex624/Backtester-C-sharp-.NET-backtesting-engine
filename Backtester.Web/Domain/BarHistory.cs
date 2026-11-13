using System.Collections;

namespace Backtester.Web.Domain;

/// <summary>
/// Vue en lecture seule sur les <c>visibleCount</c> premières barres d'une série.
/// C'est le mécanisme anti look-ahead : une stratégie ne peut lire que le passé,
/// toute tentative d'accès à une barre future lève une exception.
/// </summary>
public sealed class BarHistory : IReadOnlyList<Bar>
{
    private readonly IReadOnlyList<Bar> _all;

    public BarHistory(IReadOnlyList<Bar> all, int visibleCount)
    {
        ArgumentNullException.ThrowIfNull(all);
        if (visibleCount < 0 || visibleCount > all.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(visibleCount), "Nombre de barres visibles invalide.");
        }

        _all = all;
        Count = visibleCount;
    }

    public int Count { get; }

    public Bar this[int index] =>
        (uint)index < (uint)Count
            ? _all[index]
            : throw new ArgumentOutOfRangeException(nameof(index), "Barre dans le futur : accès interdit (look-ahead).");

    /// <summary>Dernière barre visible (la barre courante).</summary>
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
