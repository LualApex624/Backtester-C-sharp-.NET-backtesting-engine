namespace Backtester.Web.Indicators;

/// <summary>Bandes de Bollinger : bande haute, moyenne mobile, bande basse (même longueur que la série d'entrée).</summary>
public sealed record BollingerBands(double[] Upper, double[] Middle, double[] Lower);

/// <summary>MACD : ligne MACD (EMA rapide − EMA lente), ligne de signal (EMA du MACD) et histogramme (MACD − signal).</summary>
public sealed record MacdResult(double[] Macd, double[] Signal, double[] Histogram);
