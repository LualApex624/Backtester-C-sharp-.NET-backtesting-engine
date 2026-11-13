# Backtester — a C# / .NET backtesting engine

A web application (Blazor, .NET 8) that replays trading strategies on historical prices and measures their performance.
Project for the ST2OOS course (EFREI, 2026/2027).

## What the application does

- Retrieves historical prices (daily or weekly) from the **Twelve Data** API, keeps them in a local cache, or reads them from CSV files.
- Provides **6 strategies** and a **Buy & Hold** benchmark; each strategy has adjustable parameters in the interface.
- Simulates bar by bar: signal at the close, execution at the next open, fees and slippage on every order.
- Computes: cumulative return, annualized return, average return per period, volatility, Sharpe ratio, maximum drawdown, number of orders, win rate.
- Displays the equity curve, drawdown, metrics and order list, and generates a **printable HTML report** (print it to PDF from the browser).

## Requirements

- [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0)
- A free [Twelve Data](https://twelvedata.com) API key (800 calls per day) — optional if you use CSV files.

## Getting started

```bash
git clone <repository-url>
cd Backtester

# API key: stored outside the code (never in git)
dotnet user-secrets init --project Backtester.Web
dotnet user-secrets set "TwelveData:ApiKey" "YOUR_KEY" --project Backtester.Web

dotnet run --project Backtester.Web
```

Then open the address printed in the terminal (for example `http://localhost:5256`).

Alternatively, put the key in `Backtester.Web/appsettings.Development.json` (this file is git-ignored):

```json
{ "TwelveData": { "ApiKey": "YOUR_KEY" } }
```

The key is read when the application starts: restart it after changing the key.

### Without an API key: CSV files

Drop files into `Backtester.Web/market-data/csv/`:

- `AAPL.csv` or `AAPL_daily.csv` for daily data, `AAPL_weekly.csv` for weekly data;
- columns `date, open, high, low, close` (and optionally `volume`); separator `,` or `;`; dates `YYYY-MM-DD`.

Downloaded prices are cached in `Backtester.Web/market-data/cache/` (12 hours); if the API is unavailable, the cache is used even when stale.

## Using the application

1. Pick a strategy, an asset (two for ratio trading), the frequency, the period, the capital and the fees.
2. Adjust the strategy parameters.
3. Click **Run backtest**, then optionally **Download report (HTML)**; open it in a browser and print it to PDF if needed.

## Strategies

| Strategy | Rule |
|---|---|
| Moving average crossover | Buy when the short average crosses above the long one, exit on the opposite cross |
| Mean reversion (RSI) | Buy below the oversold threshold, exit above the overbought threshold |
| Mean reversion (Bollinger) | Buy below the lower band, exit when price returns to the mean |
| Momentum (MACD) | Buy when the MACD crosses above its signal line, exit on the opposite cross |
| Breakout (Donchian) | Buy when the close exceeds the highest high of the previous N bars, exit below the lowest low of the previous M bars |
| Ratio trading (2 assets) | Z-score of the log of the A/B ratio: reversion towards the mean, 50% legs |
| Buy & Hold | Benchmark |

All strategies are long-only except ratio trading (one short leg). Details and deviations from the assignment: [docs/decisions.md](docs/decisions.md).

### Adding your own strategy

One C# class is enough, and it appears automatically in the interface: see [docs/custom-strategy.md](docs/custom-strategy.md).

## Architecture

```
Backtester.Web/
  Domain/       Bar, PriceSeries, IStrategy, TargetWeights… (core types)
  Indicators/   SMA, EMA, RSI, MACD, Bollinger, z-score… (causal: never look ahead)
  Strategies/   the strategies + a reflection-based catalog
  Engine/       bar-by-bar backtest engine
  Metrics/      performance metrics
  Data/         Twelve Data, CSV, file cache, fallback chain
  Services/     BacktestService, HTML report
  Components/   Blazor interface (page, SVG charts)
Backtester.Tests/   xUnit tests
docs/               design decisions, strategy template, demo script
```

Principles:

- **No look-ahead**: a strategy only receives a read-only history that throws if it tries to access a future bar; indicators are tested to depend only on the past.
- **`decimal` for money, `double` for statistics.**
- Design decisions: [docs/decisions.md](docs/decisions.md).

## Tests

```bash
dotnet test
```

The tests cover the indicators, the engine (execution, fees, positions), the metrics, the strategies (hand-checked values, absence of look-ahead), the data providers and the report.

## Known limitations

- Prices are split-adjusted **without dividends**: price return only.
- One period and one parameter set per run, with no out-of-sample validation: risk of overfitting.
- No leverage, taxes, market impact or liquidity modelling.
- Twelve Data free tier: 8 calls per minute, 800 per day, 5,000 bars per request.
