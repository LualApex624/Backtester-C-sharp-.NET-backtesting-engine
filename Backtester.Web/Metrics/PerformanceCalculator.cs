using Backtester.Web.Domain;
using Backtester.Web.Engine;

namespace Backtester.Web.Metrics;

/// <summary>
/// Computes metrics from the engine result (decision D13). Calculations use <c>double</c> (D6).
/// <list type="bullet">
/// <item>Period return: E(t) / E(t-1) - 1.</item>
/// <item>Annualization: 252 periods per year for daily data, 52 for weekly.</item>
/// <item>Volatility: sample standard deviation of returns × √periods per year.</item>
/// <item>Sharpe: (mean return - risk-free rate per period) / standard deviation × √periods per year; 0 if the standard deviation is zero.</item>
/// <item>CAGR: (final value / initial capital)^(1 / years) - 1, years = calendar days / 365.25.</item>
/// <item>Closed trade: a fill whose realized gain is non-zero; winning trade: realized gain &gt; 0.</item>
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

    /// <param name="riskFreeRate">Annual risk-free rate (0.02 = 2%).</param>
    public static PerformanceMetrics Compute(BacktestResult result, Timeframe timeframe, double riskFreeRate = 0.0)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.Equity.Count < 2)
        {
            throw new ArgumentException("At least two equity points are required.", nameof(result));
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
