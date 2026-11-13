using Backtester.Web.Domain;

namespace Backtester.Tests.Domain;

internal static class TestData
{
    /// <summary>Barres journalières consécutives, clôtures 100, 101, 102…</summary>
    public static List<Bar> Bars(int count, decimal startClose = 100m)
    {
        var list = new List<Bar>();
        var start = new DateOnly(2026, 1, 5);
        for (var i = 0; i < count; i++)
        {
            var close = startClose + i;
            list.Add(new Bar(start.AddDays(i), close, close + 1m, close - 1m, close, 1_000 + i));
        }

        return list;
    }
}
