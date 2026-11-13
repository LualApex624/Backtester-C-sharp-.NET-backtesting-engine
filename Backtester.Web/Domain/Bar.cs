namespace Backtester.Web.Domain;

/// <summary>Une barre de prix (OHLCV) pour une période (jour ou semaine).</summary>
/// <remarks>Les prix sont en <c>decimal</c> (décision D6).</remarks>
public sealed record Bar(DateOnly Date, decimal Open, decimal High, decimal Low, decimal Close, long Volume)
{
    /// <summary>Vrai si les prix sont strictement positifs et cohérents (Low ≤ Open/Close ≤ High).</summary>
    public bool IsConsistent =>
        Low > 0m
        && Low <= High
        && Low <= Open && Open <= High
        && Low <= Close && Close <= High
        && Volume >= 0;
}
