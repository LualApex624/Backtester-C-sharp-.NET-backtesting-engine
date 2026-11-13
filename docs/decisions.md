# Technical decisions

Last updated: 2026-11-13. Each decision was validated before implementation.

## Scope
- Assignment: a backtesting application in C# / .NET with a web interface; market data from Alpha Vantage "or any other API of your choosing".
- Deliverables: code (backend + frontend), report, 5-minute demo video.

## Foundations
| # | Decision | Rationale |
|---|---|---|
| D1 | JetBrains Rider | Already the tool in use |
| D2 | Modular monolith: 2 projects (`Backtester.Web`, `Backtester.Tests`), folders `Domain/`, `Indicators/`, `Strategies/`, `Engine/`, `Metrics/`, `Data/`, `Services/`, `Components/` | Less setup; `Domain` and `Engine` never depend on the web layer |
| D3 | Private repo, one branch per module, Conventional Commits, GitHub Actions CI (build + tests) | Readable history, `main` always working |

## Data
| # | Decision | Rationale |
|---|---|---|
| D4 | Twelve Data (main source) + CSV import | Alpha Vantage free tier: 100 points per request, 25 requests/day. Twelve Data: 5,000 points per request, 800 calls/day. AAPL test: 5,000 bars from 2006-12-28 to 2026-11-12, no gaps |
| D5 | Local cache as CSV files (`market-data/cache/SYMBOL_daily.csv`), refreshed after 12 hours; a stale cache is used if the API fails. **Changed from the initial SQLite + EF Core plan** | Much simpler (no database, no extra package) and enough for "cache locally"; the files are human-readable |
| D6 | `decimal` for prices, cash and portfolio value; `double` for statistics | Monetary exactness / statistical computation |
| D11 | Weekly bars fetched from the API (`interval=1week`), one cache file per (symbol, interval) | Simpler than resampling. The bar of the current, unfinished week is dropped |

Known limitation: prices are split-adjusted; dividends appear not to be included (price return, not total return). To be stated in the report.

## Engine
| # | Decision | Rationale |
|---|---|---|
| D7 | Bar by bar | Avoids look-ahead by construction |
| D8 | Signal at the close of t, execution at the open of t+1 | No optimistic fills |
| D9 | Signed quantities (long/short in the engine), long-only all-in by default, 5 bps fees + 5 bps slippage, configurable starting capital | Ratio trading needs a short leg |
| D10 | Multi-asset from the start | Ratio trading uses two assets |
| D18 | `IStrategy` returns target weights per asset; the engine converts them into orders | Single asset: 0 or 1. Ratio trading and future portfolio strategies need no rewrite |
| D12 | Strategies = C# classes with parameters declared by attributes; the UI builds its form by reflection; a template is provided | Matches the "templates" requirement of the assignment |
| D13 | Sharpe with √252, risk-free rate 0 (configurable); cumulative return, CAGR, volatility, max drawdown, number of trades, win rate | Standard |

## Strategies (6) + benchmark
1. Moving Average Crossover (SMA)
2. Mean Reversion RSI
3. Mean Reversion Bollinger
4. Momentum MACD (standard: EMA12 − EMA26, signal EMA9). The assignment PDF reverses the subtraction: mention in the report
5. Breakout (Donchian)
6. Ratio Trading (z-score of the log ratio of two stocks, e.g. KO/PEP)
+ Buy & Hold as the benchmark.

## Interface and deliverables
| # | Decision |
|---|---|
| D14 | Blazor Web App (server interactivity) |
| D15 | Charts: hand-written SVG component (`LineChart`), no third-party package. **Changed from the initial Blazor-ApexCharts plan** — fewer dependencies and nothing to break |
| D16 | Report: standalone printable HTML (styles and charts embedded), downloaded from the results page |
| D17 | xUnit tests (indicators, engine, anti look-ahead, strategies, data, report); API key through user-secrets or the git-ignored `appsettings.Development.json` |

## Engine details (Engine module)
- A symbol is only traded when its target weight changes; between two signals the position drifts with the price (no daily rebalancing).
- D19: gross exposure (sum of |weights|) capped at 100% by default — no hidden leverage.
- Fractional shares; sizing keeps a margin for fees and slippage.
- Average cost basis, fees included: the realized gain of each closing fill is net of fees.
- No borrowing costs or margin calls on short positions (simplification to state in the report).
- Dates are aligned by an inner join across symbols.

## Metric definitions (Metrics module)
- Period return: E(t)/E(t-1) − 1; annualized with √252 (daily) or √52 (weekly).
- Volatility: sample standard deviation (n − 1) of returns, annualized.
- Sharpe: (mean return − risk-free rate / periods per year) / standard deviation × √periods per year; 0 if the standard deviation is zero. Risk-free rate: 0 by default, configurable.
- CAGR: (final value / initial capital)^(1 / years) − 1, years = calendar days / 365.25.
- Max drawdown: largest relative drop from a peak (negative value).
- Closed trade = a fill whose realized gain is non-zero; win rate = winners / closed (fees included).
- Limitation: a Sharpe ratio or CAGR computed over a short period is not very meaningful; to recall in the report.

## Strategy rules (Strategies module)
- Strategies keep no state: at each close they recompute the weights of the whole visible history and keep the last one. Simple, testable, free of look-ahead; O(n²) cost is acceptable for a few thousand bars.
- Discovery by reflection: any class marked `[StrategyInfo]` appears in the catalog; its properties marked `[Param]` feed the UI form (D12).
- SMA crossover: buy on the upward cross, exit on the downward cross (only observed crossings trigger, not the initial state).
- RSI: buy below the oversold threshold, exit above the overbought threshold, position kept in between.
- Bollinger: buy below the lower band; exit at the middle band by default (the assignment guide suggests the upper band, available as an option) — a deliberate deviation: exiting at the upper band keeps the position open for a very long time.
- MACD: MACD / signal line crossover ("simple" momentum: ROC not retained).
- Breakout: buy if the close exceeds the highest high of the previous N bars, exit below the lowest low of the previous M bars (Donchian channel).
- Ratio trading: z-score of the A/B log ratio; entry at ±EntryZ, exit when |z| falls back under ExitZ; 50% legs (gross exposure 100%).
- Buy & Hold: benchmark.

## Data layer (Data and Services modules)
- Provider chain: local cache around Twelve Data first; if that fails, CSV files from `market-data/csv`. Both errors are reported together when both fail.
- CSV files: `SYMBOL_daily.csv` / `SYMBOL_weekly.csv` (or `SYMBOL.csv` for daily data); the separator (`,` or `;`) is detected automatically.
- The benchmark (Buy & Hold on the first asset) runs over exactly the same dates as the strategy so the comparison is fair.
