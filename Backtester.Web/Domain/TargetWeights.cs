namespace Backtester.Web.Domain;

/// <summary>
/// Poids cibles par symbole (décision D18), en fraction de la valeur du portefeuille :
/// +1 = 100 % long, 0 = pas de position, -0,5 = 50 % short. Un symbole absent vaut 0.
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
            throw new ArgumentException("Le symbole est obligatoire.", nameof(symbol));
        }

        return symbol.Trim().ToUpperInvariant();
    }
}
