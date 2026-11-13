# Demo video script (5 minutes)

Rehearse once before recording. Prepare: application running, API key configured, one request already made (data cached), browser in full screen.

| Time | On screen | What to say |
|---|---|---|
| 0:00 – 0:30 | Application home page | Introduce the project: a backtesting engine in C#/.NET, a Blazor interface, Twelve Data as the data source. State the plan: demo, results, architecture. |
| 0:30 – 1:30 | Choose *Moving average crossover*, asset AAPL, daily. Show the parameters (50/200). Run. | The parameters come from the strategy itself (form generated automatically). Signal at the close, execution at the next open, fees and slippage. |
| 1:30 – 2:30 | Equity curve, drawdown, metrics table | Compare with Buy & Hold. Explain annualized return, volatility, Sharpe, maximum drawdown. Say honestly whether the strategy beats the benchmark. |
| 2:30 – 3:15 | Orders list | Show buys/sells, fees, realized gain. |
| 3:15 – 4:00 | Switch to *Ratio trading* (KO / PEP) or *RSI*, run again | Show that adding a strategy only takes one class (open `docs/custom-strategy.md` or a strategy's code for a few seconds). |
| 4:00 – 4:30 | Switch to weekly, change the period, download the report and open it | Standalone HTML report, printable to PDF: configuration, metrics, charts, assumptions and limitations. |
| 4:30 – 5:00 | Terminal: `dotnet test` (all tests pass), then the folder layout from the README | Layered architecture; tests; guarantee against look-ahead; limitations (dividends, overfitting). Conclusion. |

## Tips

- One sentence per screen: the jury should understand without reading.
- Have a plan B if the network drops: CSV files in `market-data/csv` and a filled cache.
- Never show the API key on screen.
