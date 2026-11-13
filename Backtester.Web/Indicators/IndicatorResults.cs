namespace Backtester.Web.Indicators;

/// <summary>Bollinger Bands: upper band, moving average, lower band (same length as the input series).</summary>
public sealed record BollingerBands(double[] Upper, double[] Middle, double[] Lower);

/// <summary>MACD: MACD line (fast EMA − slow EMA), signal line (EMA of the MACD) and histogram (MACD − signal).</summary>
public sealed record MacdResult(double[] Macd, double[] Signal, double[] Histogram);
