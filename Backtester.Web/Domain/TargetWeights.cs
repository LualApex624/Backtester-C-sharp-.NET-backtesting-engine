namespace Backtester.Web.Domain;

/// <summary>
/// Target weights per symbol (decision D18), as a fraction of portfolio value:
/// +1 = 100% long, 0 = no position, -0.5 = 50% short. A missing symbol counts as 0.
/// </summary>
public sealed class TargetWeights
{
    private readonly Dictionary<string, decimal> _weights = new();

    public IReadOnlyDictionary<string, decimal> All => _weights;

    public TargetWeights Set(string symbol, decimal weight)
    {
        _weights[Normalize(symbol)] = weight;
        return this;
    }

    public decimal Get(string symbol) =>
        _weights.TryGetValue(Normalize(symbol), out var weight) ? weight : 0m;

    private static string Normalize(string symbol)
    {
        if (string.IsNullOrWhiteSpace(symbol))
        {
            throw new ArgumentException("The symbol is required.", nameof(symbol));
        }

        return symbol.Trim().ToUpperInvariant();
    }
}
