namespace Backtester.Web.Domain;

/// <summary>A price bar (OHLCV) for one period (day or week).</summary>
/// <remarks>Prices are <c>decimal</c> (decision D6).</remarks>
public sealed record Bar(DateOnly Date, decimal Open, decimal High, decimal Low, decimal Close, long Volume)
{
    /// <summary>True if prices are strictly positive and consistent (Low ≤ Open/Close ≤ High).</summary>
    public bool IsConsistent =>
        Low > 0m
        && Low <= High
        && Low <= Open && Open <= High
        && Low <= Close && Close <= High
        && Volume >= 0;
}
