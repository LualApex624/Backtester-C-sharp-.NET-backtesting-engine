namespace Backtester.Tests.Indicators;

internal static class SeriesAssert
{
    public const double NaN = double.NaN;

    /// <summary>Compares two series element by element; expected NaN = actual NaN.</summary>
    public static void Equal(double[] expected, double[] actual, double tolerance = 1e-9)
    {
        Assert.Equal(expected.Length, actual.Length);
        for (var i = 0; i < expected.Length; i++)
        {
            if (double.IsNaN(expected[i]))
            {
                Assert.True(double.IsNaN(actual[i]), $"Index {i}: expected NaN, got {actual[i]}.");
            }
            else
            {
                Assert.True(
                    Math.Abs(expected[i] - actual[i]) <= tolerance,
                    $"Index {i}: expected {expected[i]}, got {actual[i]}.");
            }
        }
    }
}
