using Backtester.Web.Domain;

namespace Backtester.Web.Indicators;

/// <summary>
/// Indicateurs techniques. Chaque méthode renvoie un tableau de même longueur que l'entrée ;
/// la valeur à l'index i n'utilise que les valeurs d'index ≤ i (pas de look-ahead).
/// Tant que l'indicateur n'a pas assez de données (période de chauffe), la valeur est <see cref="double.NaN"/>.
/// Les calculs sont en <c>double</c> (décision D6). Les entrées ne doivent pas contenir de NaN
/// (sauf pour <see cref="Ema"/>, qui ignore les NaN de tête).
/// </summary>
public static class TechnicalIndicators
{
    // ---------- Extraction depuis les barres ----------

    public static double[] Closes(IEnumerable<Bar> bars) => bars.Select(b => (double)b.Close).ToArray();

    public static double[] Highs(IEnumerable<Bar> bars) => bars.Select(b => (double)b.High).ToArray();

    public static double[] Lows(IEnumerable<Bar> bars) => bars.Select(b => (double)b.Low).ToArray();

    // ---------- Moyennes mobiles ----------

    /// <summary>Moyenne mobile simple sur <paramref name="period"/> valeurs.</summary>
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
    /// Moyenne mobile exponentielle (alpha = 2 / (période + 1)), initialisée par la SMA des
    /// <paramref name="period"/> premières valeurs valides.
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

    // ---------- Oscillateurs ----------

    /// <summary>RSI de Wilder (0 à 100). Premier point à l'index <paramref name="period"/>.</summary>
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
    /// MACD standard : EMA rapide − EMA lente (12 et 26 par défaut), ligne de signal = EMA(9) du MACD,
    /// histogramme = MACD − signal. (Attention : le PDF du sujet inverse la soustraction.)
    /// </summary>
    public static MacdResult Macd(
        IReadOnlyList<double> values, int fastPeriod = 12, int slowPeriod = 26, int signalPeriod = 9)
    {
        ValidatePeriod(fastPeriod, nameof(fastPeriod));
        ValidatePeriod(slowPeriod, nameof(slowPeriod));
        ValidatePeriod(signalPeriod, nameof(signalPeriod));
        if (fastPeriod >= slowPeriod)
        {
            throw new ArgumentException("La période rapide doit être inférieure à la période lente.");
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

    // ---------- Volatilité et écarts ----------

    /// <summary>Écart-type glissant (population, diviseur n) sur <paramref name="period"/> valeurs.</summary>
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

    /// <summary>Bandes de Bollinger : SMA ± <paramref name="numStdDev"/> écarts-types (population).</summary>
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
    /// Z-score glissant : (valeur − moyenne) / écart-type sur la fenêtre qui se termine à l'index i.
    /// Vaut 0 si la fenêtre est plate (écart-type nul).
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

    // ---------- Breakout (canal de Donchian) ----------

    /// <summary>
    /// Plus haut des <paramref name="period"/> valeurs PRÉCÉDENTES (la valeur courante est exclue),
    /// pour pouvoir tester « la clôture d'aujourd'hui dépasse le plus haut passé ».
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

    /// <summary>Plus bas des <paramref name="period"/> valeurs PRÉCÉDENTES (la valeur courante est exclue).</summary>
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

    /// <summary>Logarithme du ratio a/b, terme à terme (prix strictement positifs, séries alignées).</summary>
    public static double[] LogRatio(IReadOnlyList<double> a, IReadOnlyList<double> b)
    {
        if (a.Count != b.Count)
        {
            throw new ArgumentException("Les deux séries doivent avoir la même longueur.");
        }

        var result = new double[a.Count];
        for (var i = 0; i < a.Count; i++)
        {
            result[i] = Math.Log(a[i] / b[i]);
        }

        return result;
    }

    // ---------- Utilitaires internes ----------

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
            throw new ArgumentOutOfRangeException(paramName, "La période doit être supérieure ou égale à 1.");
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
