using Backtester.Web.Engine;

namespace Backtester.Web.Services;

public static class EquityAnalysis
{
    /// <summary>Drawdown à chaque point : équité / plus haut atteint - 1 (0 au sommet, négatif en dessous).</summary>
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
