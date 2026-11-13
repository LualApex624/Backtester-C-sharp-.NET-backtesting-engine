namespace Backtester.Tests.Indicators;

internal static class SeriesAssert
{
    public const double NaN = double.NaN;

    /// <summary>Compare deux séries terme à terme ; NaN attendu = NaN obtenu.</summary>
    public static void Equal(double[] expected, double[] actual, double tolerance = 1e-9)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            if (double.IsNaN(expected[i]))
            {
                Assert.True(double.IsNaN(actual[i]), $"Index {i} : NaN attendu, obtenu {actual[i]}.");
            }
            else
            {
                Assert.True(
                    Math.Abs(expected[i] - actual[i]) <= tolerance,
                    $"Index {i} : attendu {expected[i]}, obtenu {actual[i]}.");
            }
        }
    }
}
