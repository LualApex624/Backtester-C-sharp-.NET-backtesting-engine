namespace Backtester.Web.Components.Charts;

/// <summary>A curve to draw: name, CSS color, one value per date.</summary>
public sealed record ChartSeries(string Name, string Color, IReadOnlyList<double> Values);
