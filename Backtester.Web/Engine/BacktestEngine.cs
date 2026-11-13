using Backtester.Web.Domain;

namespace Backtester.Web.Engine;

/// <summary>
/// Moteur bar par bar (décisions D7 à D10, D18).
/// À la clôture de la barre t, la stratégie renvoie des poids cibles ; ils sont exécutés à l'OUVERTURE de t+1.
/// Un symbole n'est négocié que si son poids cible change (les positions dérivent avec les prix entre deux signaux).
/// Parts fractionnaires. La trésorerie peut devenir très légèrement négative lors d'une rotation complète
/// (frais), ce qui revient à un petit découvert : simplification assumée.
/// </summary>
public sealed class BacktestEngine
{
    public BacktestResult Run(IStrategy strategy, MarketData market, BacktestSettings settings)
    {
        ArgumentNullException.ThrowIfNull(strategy);
        ArgumentNullException.ThrowIfNull(market);
        ArgumentNullException.ThrowIfNull(settings);

        if (settings.InitialCapital <= 0m)
        {
            throw new ArgumentException("Le capital initial doit être strictement positif.", nameof(settings));
        }

        if (settings.FeeBps < 0m || settings.SlippageBps < 0m)
        {
            throw new ArgumentException("Les frais et le slippage ne peuvent pas être négatifs.", nameof(settings));
        }

        if (settings.MaxGrossExposure <= 0m)
        {
            throw new ArgumentException("L'exposition brute maximale doit être strictement positive.", nameof(settings));
        }

        var feeRate = settings.FeeBps / 10_000m;
        var slippageRate = settings.SlippageBps / 10_000m;
        var costRate = feeRate + slippageRate;

        var symbols = market.Symbols;
        var positions = symbols.ToDictionary(s => s, _ => new Position());
        var lastTargets = symbols.ToDictionary(s => s, _ => 0m);
        var cash = settings.InitialCapital;
        var fills = new List<Fill>();
        var equityCurve = new List<EquityPoint>(market.Count);
        Dictionary<string, decimal>? pending = null;

        for (var t = 0; t < market.Count; t++)
        {
            var date = market.Dates[t];

            // 1) Ouverture de la barre t : on exécute les poids décidés à la clôture de t-1.
            if (pending is not null)
            {
                var equityOpen = cash + symbols.Sum(s => positions[s].Quantity * market.BarAt(s, t).Open);
                if (equityOpen > 0m)
                {
                    foreach (var symbol in symbols)
                    {
                        var weight = pending[symbol];
                        if (Math.Abs(weight - lastTargets[symbol]) < 0.000000001m)
                        {
                            continue; // pas de changement de signal : pas de trade
                        }

                        lastTargets[symbol] = weight;
                        var open = market.BarAt(symbol, t).Open;

                        // On dimensionne avec une marge pour les coûts, afin de ne pas dépasser le capital.
                        var targetQuantity = weight * equityOpen / (open * (1m + costRate));
                        var delta = targetQuantity - positions[symbol].Quantity;
                        if (delta == 0m)
                        {
                            continue;
                        }

                        var direction = delta > 0m ? 1m : -1m;
                        var fillPrice = open * (1m + direction * slippageRate);
                        var fee = Math.Abs(delta) * fillPrice * feeRate;
                        cash -= delta * fillPrice + fee;

                        var realized = ApplyFill(positions[symbol], delta, fillPrice, fee);
                        fills.Add(new Fill(date, symbol, delta, fillPrice, fee, realized));
                    }
                }

                pending = null;
            }

            // 2) Clôture de la barre t : valorisation du portefeuille.
            var equityClose = cash + symbols.Sum(s => positions[s].Quantity * market.BarAt(s, t).Close);
            equityCurve.Add(new EquityPoint(date, equityClose));

            // 3) Décision de la stratégie (elle ne voit que le passé) ; exécutée à l'ouverture suivante.
            if (t < market.Count - 1 && t + 1 >= strategy.WarmupBars)
            {
                var weights = strategy.OnBar(market.CreateContext(t))
                    ?? throw new InvalidOperationException($"La stratégie « {strategy.Name} » a renvoyé null.");
                ValidateWeights(weights, symbols, settings.MaxGrossExposure);
                pending = symbols.ToDictionary(s => s, s => weights.Get(s));
            }
        }

        return new BacktestResult(strategy.Name, settings, equityCurve, fills);
    }

    private static void ValidateWeights(TargetWeights weights, IReadOnlyList<string> symbols, decimal maxGross)
    {
        var gross = 0m;
        foreach (var (symbol, weight) in weights.All)
        {
            if (!symbols.Contains(symbol))
            {
                throw new InvalidOperationException($"Poids défini pour un symbole absent du marché : {symbol}.");
            }

            gross += Math.Abs(weight);
        }

        if (gross > maxGross + 0.000001m)
        {
            throw new InvalidOperationException(
                $"Exposition brute {gross:P0} supérieure au maximum autorisé {maxGross:P0}.");
        }
    }

    /// <summary>
    /// Met à jour la position (coût moyen) et renvoie le gain réalisé. Les frais sont intégrés au prix de revient :
    /// prix effectif = prix d'exécution + signe × frais / quantité.
    /// </summary>
    private static decimal ApplyFill(Position position, decimal delta, decimal fillPrice, decimal fee)
    {
        var effectivePrice = fillPrice + Math.Sign(delta) * fee / Math.Abs(delta);
        var realized = 0m;

        if (position.Quantity == 0m || Math.Sign(position.Quantity) == Math.Sign(delta))
        {
            // Ouverture ou renforcement de la position.
            var newQuantity = position.Quantity + delta;
            position.AveragePrice =
                (position.AveragePrice * Math.Abs(position.Quantity) + effectivePrice * Math.Abs(delta))
                / Math.Abs(newQuantity);
            position.Quantity = newQuantity;
        }
        else
        {
            // Réduction, clôture ou inversion de la position.
            var closed = Math.Min(Math.Abs(delta), Math.Abs(position.Quantity));
            realized = closed * (effectivePrice - position.AveragePrice) * Math.Sign(position.Quantity);

            var newQuantity = position.Quantity + delta;
            if (newQuantity == 0m)
            {
                position.AveragePrice = 0m;
            }
            else if (Math.Sign(newQuantity) != Math.Sign(position.Quantity))
            {
                position.AveragePrice = effectivePrice; // inversion : le reste ouvre une nouvelle position
            }

            position.Quantity = newQuantity;
        }

        return realized;
    }

    private sealed class Position
    {
        public decimal Quantity;
        public decimal AveragePrice;
    }
}
