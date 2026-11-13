using Backtester.Web.Domain;

namespace Backtester.Web.Engine;

/// <summary>
/// Bar-by-bar engine (decisions D7 to D10, D18).
/// At the close of bar t, the strategy returns target weights; they are executed at the OPEN of t+1.
/// A symbol is only traded when its target weight changes (positions drift with prices between signals).
/// Fractional shares. Cash can become very slightly negative on a full rotation
/// (fees), which amounts to a tiny overdraft: an accepted simplification.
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
            throw new ArgumentException("Initial capital must be strictly positive.", nameof(settings));
        }

        if (settings.FeeBps < 0m || settings.SlippageBps < 0m)
        {
            throw new ArgumentException("Fees and slippage cannot be negative.", nameof(settings));
        }

        if (settings.MaxGrossExposure <= 0m)
        {
            throw new ArgumentException("Maximum gross exposure must be strictly positive.", nameof(settings));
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

            // 1) Open of bar t: execute the weights decided at the close of t-1.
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
                            continue; // signal unchanged: no trade
                        }

                        lastTargets[symbol] = weight;
                        var open = market.BarAt(symbol, t).Open;

                        // Size with a margin for costs so the capital is not exceeded.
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

            // 2) Close of bar t: mark the portfolio to market.
            var equityClose = cash + symbols.Sum(s => positions[s].Quantity * market.BarAt(s, t).Close);
            equityCurve.Add(new EquityPoint(date, equityClose));

            // 3) Strategy decision (it only sees the past); executed at the next open.
            if (t < market.Count - 1 && t + 1 >= strategy.WarmupBars)
            {
                var weights = strategy.OnBar(market.CreateContext(t))
                    ?? throw new InvalidOperationException($"Strategy \"{strategy.Name}\" returned null.");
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
                throw new InvalidOperationException($"Weight set for a symbol that is not in the market: {symbol}.");
            }

            gross += Math.Abs(weight);
        }

        if (gross > maxGross + 0.000001m)
        {
            throw new InvalidOperationException(
                $"Gross exposure {gross:P0} exceeds the allowed maximum {maxGross:P0}.");
        }
    }

    /// <summary>
    /// Updates the position (average cost) and returns the realized gain. Fees are folded into the cost basis:
    /// effective price = fill price + sign × fee / quantity.
    /// </summary>
    private static decimal ApplyFill(Position position, decimal delta, decimal fillPrice, decimal fee)
    {
        var effectivePrice = fillPrice + Math.Sign(delta) * fee / Math.Abs(delta);
        var realized = 0m;

        if (position.Quantity == 0m || Math.Sign(position.Quantity) == Math.Sign(delta))
        {
            // Opening or adding to the position.
            var newQuantity = position.Quantity + delta;
            position.AveragePrice =
                (position.AveragePrice * Math.Abs(position.Quantity) + effectivePrice * Math.Abs(delta))
                / Math.Abs(newQuantity);
            position.Quantity = newQuantity;
        }
        else
        {
            // Reducing, closing or reversing the position.
            var closed = Math.Min(Math.Abs(delta), Math.Abs(position.Quantity));
            realized = closed * (effectivePrice - position.AveragePrice) * Math.Sign(position.Quantity);

            var newQuantity = position.Quantity + delta;
            if (newQuantity == 0m)
            {
                position.AveragePrice = 0m;
            }
            else if (Math.Sign(newQuantity) != Math.Sign(position.Quantity))
            {
                position.AveragePrice = effectivePrice; // reversal: the remainder opens a new position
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
