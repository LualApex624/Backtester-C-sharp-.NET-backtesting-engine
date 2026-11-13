namespace Backtester.Web.Components.Charts;

/// <summary>Une courbe à tracer : nom, couleur CSS, une valeur par date.</summary>
public sealed record ChartSeries(string Name, string Color, IReadOnlyList<double> Values);
