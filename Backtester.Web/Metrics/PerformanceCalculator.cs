using Backtester.Web.Domain;
using Backtester.Web.Engine;

namespace Backtester.Web.Metrics;

/// <summary>
/// Calcule les métriques à partir du résultat du moteur (décision D13). Calculs en <c>double</c> (D6).
/// <list type="bullet">
/// <item>Rendement d'une période : E(t) / E(t-1) - 1.</item>
/// <item>Annualisation : 252 périodes par an en journalier, 52 en hebdomadaire.</item>
/// <item>Volatilité : écart-type d'échantillon des rendements × √périodes par an.</item>
/// <item>Sharpe : (rendement moyen - taux sans risque par période) / écart-type × √périodes par an ; 0 si l'écart-type est nul.</item>
/// <item>CAGR : (valeur finale / capital initial)^(1 / années) - 1, années = jours calendaires / 365,25.</item>
/// <item>Trade fermé : exécution dont le gain réalisé est non nul ; trade gagnant : gain réalisé &gt; 0.</item>
/// </list>
/// </summary>
public static class PerformanceCalculator
{
    public static int PeriodsPerYear(Timeframe timeframe) => timeframe switch
    {
        Timeframe.Daily => 252,
        Timeframe.Weekly => 52,
        _ => throw new ArgumentOutOfRangeException(nameof(timeframe))
    };

    /// <param name="riskFreeRate">Taux sans risque annuel (0,02 = 2 %).</param>
    public static PerformanceMetrics Compute(BacktestResult result, Timeframe timeframe, double riskFreeRate = 0.0)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.Equity.Count < 2)
        {
            throw new ArgumentException("Au moins deux points d'équité sont nécessaires.", nameof(result));
        }

        var periodsPerYear = PeriodsPerYear(timeframe);
        var equity = result.Equity.Select(p => (double)p.Equity).ToArray();

        var returns = new double[equity.Length - 1];
        for (var i = 1; i < equity.Length; i++)
        {
            returns[i - 1] = equity[i - 1] > 0.0 ? equity[i] / equity[i - 1] - 1.0 : 0.0;
        }

        var initial = (double)result.InitialCapital;
        var final = equity[equity.Length - 1];
        var totalReturn = final / initial - 1.0;

        var firstDate = result.Equity[0].Date;
        var lastDate = result.Equity[result.Equity.Count - 1].Date;
        var years = (lastDate.DayNumber - firstDate.DayNumber) / 365.25;
        double cagr;
        if (final <= 0.0)
        {
            cagr = -1.0;
        }
        else if (years <= 0.0)
        {
            cagr = 0.0;
        }
        else
        {
            cagr = Math.Pow(final / initial, 1.0 / years) - 1.0;
        }

        var mean = returns.Average();
        var std = SampleStd(returns, mean);
        var volatility = std * Math.Sqrt(periodsPerYear);
        var riskFreePerPeriod = riskFreeRate / periodsPerYear;
        var sharpe = std <= 1e-12 ? 0.0 : (mean - riskFreePerPeriod) / std * Math.Sqrt(periodsPerYear);

        var peak = equity[0];
        var maxDrawdown = 0.0;
        foreach (var value in equity)
        {
            if (value > peak)
            {
                peak = value;
            }

            var drawdown = peak > 0.0 ? value / peak - 1.0 : 0.0;
            if (drawdown < maxDrawdown)
            {
                maxDrawdown = drawdown;
            }
        }

        var closing = result.Fills.Where(f => f.RealizedPnl != 0m).ToList();
        var wins = closing.Count(f => f.RealizedPnl > 0m);
        var winRate = closing.Count == 0 ? 0.0 : (double)wins / closing.Count;

        return new PerformanceMetrics(
            result.InitialCapital,
            result.FinalEquity,
            totalReturn,
            cagr,
            mean,
            volatility,
            sharpe,
            maxDrawdown,
            result.Fills.Count,
            closing.Count,
            winRate);
    }

    private static double SampleStd(double[] values, double mean)
    {
        if (values.Length < 2)
        {
            return 0.0;
        }

        var sum = 0.0;
        foreach (var v in values)
        {
            var d = v - mean;
            sum += d * d;
        }

        return Math.Sqrt(sum / (values.Length - 1));
    }
}
