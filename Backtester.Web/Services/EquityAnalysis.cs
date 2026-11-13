using Backtester.Web.Engine;

namespace Backtester.Web.Services;

public static class EquityAnalysis
{
    /// <summary>Drawdown at each point: equity / running peak - 1 (0 at a peak, negative below it).</summary>
    public static double[] Drawdowns(IReadOnlyList<EquityPoint> equity)
    {
        var result = new double[equity.Count];
        var peak = double.MinValue;
        for (var i = 0; i < equity.Count; i++)
        {
            var value = (double)equity[i].Equity;
            peak = Math.Max(peak, value);
            result[i] = value / peak - 1.0;
        }

        return result;
    }
}
