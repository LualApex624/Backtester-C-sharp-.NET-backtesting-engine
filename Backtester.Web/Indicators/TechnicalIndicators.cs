using Backtester.Web.Domain;

namespace Backtester.Web.Indicators;

/// <summary>
/// Technical indicators. Each method returns an array of the same length as its input;
/// the value at index i only uses values at indexes ≤ i (no look-ahead).
/// While the indicator does not have enough data yet (warm-up period), the value is <see cref="double.NaN"/>.
/// Calculations use <c>double</c> (decision D6). Inputs must not contain NaN
/// (except for <see cref="Ema"/>, which skips leading NaNs).
/// </summary>
public static class TechnicalIndicators
{
    // ---------- Extraction from bars ----------

    public static double[] Closes(IEnumerable<Bar> bars) => bars.Select(b => (double)b.Close).ToArray();

    public static double[] Highs(IEnumerable<Bar> bars) => bars.Select(b => (double)b.High).ToArray();

    public static double[] Lows(IEnumerable<Bar> bars) => bars.Select(b => (double)b.Low).ToArray();

    // ---------- Moving averages ----------

    /// <summary>Simple moving average over <paramref name="period"/> values.</summary>
    public static double[] Sma(IReadOnlyList<double> values, int period)
    {
        ValidatePeriod(period);
        var result = NewNaNArray(values.Count);
        double sum = 0;
        for (var i = 0; i < values.Count; i++)
        {
            sum += values[i];
            if (i >= period)
            {
                sum -= values[i - period];
            }

            if (i >= period - 1)
            {
                result[i] = sum / period;
            }
        }

        return result;
    }

    /// <summary>
    /// Exponential moving average (alpha = 2 / (period + 1)), seeded with the SMA of the first
    /// <paramref name="period"/> valid values.
    /// </summary>
    public static double[] Ema(IReadOnlyList<double> values, int period)
    {
        ValidatePeriod(period);
        var result = NewNaNArray(values.Count);

        var first = FirstValidIndex(values);
        if (first < 0 || values.Count - first < period)
        {
            return result;
        }

        var seedIndex = first + period - 1;
        double seed = 0;
        for (var i = first; i <= seedIndex; i++)
        {
            seed += values[i];
        }

        result[seedIndex] = seed / period;

        var alpha = 2.0 / (period + 1);
        for (var i = seedIndex + 1; i < values.Count; i++)
        {
            result[i] = alpha * values[i] + (1.0 - alpha) * result[i - 1];
        }

        return result;
    }

    // ---------- Oscillators ----------

    /// <summary>Wilder's RSI (0 to 100). First value at index <paramref name="period"/>.</summary>
    public static double[] Rsi(IReadOnlyList<double> values, int period)
    {
        ValidatePeriod(period);
        var result = NewNaNArray(values.Count);
        if (values.Count <= period)
        {
            return result;
        }

        double gain = 0;
        double loss = 0;
        for (var i = 1; i <= period; i++)
        {
            var change = values[i] - values[i - 1];
            if (change > 0)
            {
                gain += change;
            }
            else
            {
                loss -= change;
            }
        }

        var avgGain = gain / period;
        var avgLoss = loss / period;
        result[period] = RsiValue(avgGain, avgLoss);

        for (var i = period + 1; i < values.Count; i++)
        {
            var change = values[i] - values[i - 1];
            var g = change > 0 ? change : 0.0;
            var l = change < 0 ? -change : 0.0;
            avgGain = (avgGain * (period - 1) + g) / period;
            avgLoss = (avgLoss * (period - 1) + l) / period;
            result[i] = RsiValue(avgGain, avgLoss);
        }

        return result;
    }

    /// <summary>
    /// Standard MACD: fast EMA − slow EMA (12 and 26 by default), signal line = EMA(9) of the MACD,
    /// histogram = MACD − signal. (Note: the assignment PDF reverses the subtraction.)
    /// </summary>
    public static MacdResult Macd(
        IReadOnlyList<double> values, int fastPeriod = 12, int slowPeriod = 26, int signalPeriod = 9)
    {
        ValidatePeriod(fastPeriod, nameof(fastPeriod));
        ValidatePeriod(slowPeriod, nameof(slowPeriod));
        ValidatePeriod(signalPeriod, nameof(signalPeriod));
        if (fastPeriod >= slowPeriod)
        {
            throw new ArgumentException("The fast period must be smaller than the slow period.");
        }

        var fast = Ema(values, fastPeriod);
        var slow = Ema(values, slowPeriod);

        var line = NewNaNArray(values.Count);
        for (var i = 0; i < values.Count; i++)
        {
            if (!double.IsNaN(slow[i]))
            {
                line[i] = fast[i] - slow[i];
            }
        }

        var signal = Ema(line, signalPeriod);

        var histogram = NewNaNArray(values.Count);
        for (var i = 0; i < values.Count; i++)
        {
            if (!double.IsNaN(signal[i]))
            {
                histogram[i] = line[i] - signal[i];
            }
        }

        return new MacdResult(line, signal, histogram);
    }

    // ---------- Volatility and deviations ----------

    /// <summary>Rolling standard deviation (population, divisor n) over <paramref name="period"/> values.</summary>
    public static double[] RollingStd(IReadOnlyList<double> values, int period)
    {
        ValidatePeriod(period);
        var result = NewNaNArray(values.Count);
        for (var i = period - 1; i < values.Count; i++)
        {
            double sum = 0;
            for (var j = i - period + 1; j <= i; j++)
            {
                sum += values[j];
            }

            var mean = sum / period;
            double squares = 0;
            for (var j = i - period + 1; j <= i; j++)
            {
                var d = values[j] - mean;
                squares += d * d;
            }

            result[i] = Math.Sqrt(squares / period);
        }

        return result;
    }

    /// <summary>Bollinger Bands: SMA ± <paramref name="numStdDev"/> standard deviations (population).</summary>
    public static BollingerBands Bollinger(IReadOnlyList<double> values, int period, double numStdDev = 2.0)
    {
        var middle = Sma(values, period);
        var std = RollingStd(values, period);
        var upper = NewNaNArray(values.Count);
        var lower = NewNaNArray(values.Count);
        for (var i = 0; i < values.Count; i++)
        {
            if (!double.IsNaN(middle[i]))
            {
                upper[i] = middle[i] + numStdDev * std[i];
                lower[i] = middle[i] - numStdDev * std[i];
            }
        }

        return new BollingerBands(upper, middle, lower);
    }

    /// <summary>
    /// Rolling z-score: (value − mean) / standard deviation over the window ending at index i.
    /// Equals 0 if the window is flat (zero standard deviation).
    /// </summary>
    public static double[] RollingZScore(IReadOnlyList<double> values, int period)
    {
        var mean = Sma(values, period);
        var std = RollingStd(values, period);
        var result = NewNaNArray(values.Count);
        for (var i = 0; i < values.Count; i++)
        {
            if (!double.IsNaN(mean[i]))
            {
                result[i] = std[i] <= 1e-12 ? 0.0 : (values[i] - mean[i]) / std[i];
            }
        }

        return result;
    }

    // ---------- Breakout (Donchian channel) ----------

    /// <summary>
    /// Highest of the <paramref name="period"/> PREVIOUS values (the current value is excluded),
    /// so that "today's close exceeds the past high" can be tested.
    /// </summary>
    public static double[] HighestPrevious(IReadOnlyList<double> values, int period)
    {
        ValidatePeriod(period);
        var result = NewNaNArray(values.Count);
        for (var i = period; i < values.Count; i++)
        {
            var max = double.NegativeInfinity;
            for (var j = i - period; j < i; j++)
            {
                if (values[j] > max)
                {
                    max = values[j];
                }
            }

            result[i] = max;
        }

        return result;
    }

    /// <summary>Lowest of the <paramref name="period"/> PREVIOUS values (the current value is excluded).</summary>
    public static double[] LowestPrevious(IReadOnlyList<double> values, int period)
    {
        ValidatePeriod(period);
        var result = NewNaNArray(values.Count);
        for (var i = period; i < values.Count; i++)
        {
            var min = double.PositiveInfinity;
            for (var j = i - period; j < i; j++)
            {
                if (values[j] < min)
                {
                    min = values[j];
                }
            }

            result[i] = min;
        }

        return result;
    }

    // ---------- Ratio trading ----------

    /// <summary>Logarithm of the ratio a/b, element by element (strictly positive prices, aligned series).</summary>
    public static double[] LogRatio(IReadOnlyList<double> a, IReadOnlyList<double> b)
    {
        if (a.Count != b.Count)
        {
            throw new ArgumentException("Both series must have the same length.");
        }

        var result = new double[a.Count];
        for (var i = 0; i < a.Count; i++)
        {
            result[i] = Math.Log(a[i] / b[i]);
        }

        return result;
    }

    // ---------- Internal helpers ----------

    private static double RsiValue(double avgGain, double avgLoss)
    {
        if (avgLoss == 0.0)
        {
            return avgGain == 0.0 ? 50.0 : 100.0;
        }

        var rs = avgGain / avgLoss;
        return 100.0 - 100.0 / (1.0 + rs);
    }

    private static void ValidatePeriod(int period, string paramName = "period")
    {
        if (period < 1)
        {
            throw new ArgumentOutOfRangeException(paramName, "The period must be greater than or equal to 1.");
        }
    }

    private static double[] NewNaNArray(int length)
    {
        var array = new double[length];
        Array.Fill(array, double.NaN);
        return array;
    }

    private static int FirstValidIndex(IReadOnlyList<double> values)
    {
        for (var i = 0; i < values.Count; i++)
        {
            if (!double.IsNaN(values[i]))
            {
                return i;
            }
        }

        return -1;
    }
}
