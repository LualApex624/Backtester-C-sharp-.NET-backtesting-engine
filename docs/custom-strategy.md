# Writing your own strategy

A strategy is a C# class placed in `Backtester.Web/Strategies/`. It appears automatically in the application
(reflection-based catalog) with a form generated from its parameters.

## Principle

At each close, the application calls `ComputeWeights` with the visible history. You return, **for every bar**, the target
portfolio weight on the asset: `1` = 100% invested, `0` = flat, `-1` = 100% short. The weight of bar `i`
must only use bars `0…i`: never look ahead. Orders are executed at the open of the next bar.

## Template

```csharp
using Backtester.Web.Domain;
using Backtester.Web.Indicators;

namespace Backtester.Web.Strategies;

[StrategyInfo("my-strategy", "My strategy", Order = 100,
    Description = "Long when the close is above its moving average.")]
public sealed class MyStrategy : SingleAssetStrategy
{
    [Param("Moving average period", Min = 2, Max = 200)]
    public int Period { get; set; } = 20;

    public override string Name => $"My strategy ({Period})";

    public override int WarmupBars => Period;

    public override decimal[] ComputeWeights(IReadOnlyList<Bar> bars)
    {
        var closes = TechnicalIndicators.Closes(bars);
        var sma = TechnicalIndicators.Sma(closes, Period);

        var weights = new decimal[bars.Count];
        for (var i = 0; i < bars.Count; i++)
        {
            weights[i] = !double.IsNaN(sma[i]) && closes[i] > sma[i] ? 1m : 0m;
        }

        return weights;
    }
}
```

## Available indicators

`TechnicalIndicators`: `Sma`, `Ema`, `Rsi`, `Macd`, `Bollinger`, `RollingStd`, `RollingZScore`, `HighestPrevious`,
`LowestPrevious`, `LogRatio`. Values during the warm-up period are `NaN`.

## Two-asset strategies

Implement `IStrategy` and `ISymbolBound` directly, as `RatioTradingStrategy` does (see that file): `OnBar` returns one weight per asset.
The sum of the absolute values of the weights must not exceed 100% (no leverage).
