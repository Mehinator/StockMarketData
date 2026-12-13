# StockMarketData

A market-data ingestion service with a web admin panel for the Iranian stock exchange (Bourse and Fara Bourse), built on .NET 10 and SQL Server.

It pulls daily snapshots and per-symbol price history from an external market-data HTTP API, stays inside the API's daily request quota, and keeps working through the backlog over the following days.

> Persian version: [README.fa.md](README.fa.md)

## What it does

- Downloads a daily JSON snapshot of all symbols and indicators and stores it in SQL Server.
- Seeds and maintains a per-symbol history queue (`Ingestion.t_SymbolHistoryQueue`).
- Fetches symbol history in batches sized by the quota actually left for the day, so it never overspends the API limit.
- Retries failed requests up to 3 times and carries the remaining symbols over to later days.
- Parses the raw history JSON into daily candles (`Ingestion.t_SymbolHistory`) without spending any extra API requests.
- Skips days the market is closed: Thursday, Friday, official holidays (embedded Iranian calendar data for 1404 and 1405) and manually configured dates. For years it has no data for, it only applies the weekday and manual rules; it never guesses a holiday.
- Includes a read-only, on-demand rule-based pattern scanner (see below).
- Creates its own database, schemas and Quartz tables when they are missing, and never runs a destructive statement. `sp_getapplock` lets the API and the Worker start at the same time.

## Quota control

```text
API limit (real):          500 requests per day
Internal cap:              480
Safety reserve:             20
History cap per day:       440
```

Before the queue starts, the day's real usage is read from `t_ApiDailyUsage`. The number of symbols to process is the smaller of the history cap and the capacity left after the safety reserve.

## Admin panel

A Persian, right-to-left Razor Pages panel:

- `/admin`: dashboard, quota status, and a button that runs the daily pipeline.
- `/admin/calendar`: Persian month view with events, official holidays and market-closed markers.
- `/admin/patterns`: pattern scanner.

The panel has no user authentication and is deliberately reachable from localhost only.

## Pattern scanner

On-demand and read-only: it writes no signals to the database. Eleven rules are active:

1. EMA 10 / EMA 50 bullish recent cross
2. Supertrend bullish recent flip (ATR 10, factor 3)
3. EMA 10 > EMA 20 > EMA 50 alignment (confirmation)
4. MACD 12/26/9 bullish recent cross
5. RSI 14 leaving oversold (30)
6. RSI 14 crossing above 50
7. 20-bar price breakout
8. Volume spike of at least 1.5 times the previous 20-bar average
9. Real buyer power of at least 1.5 (confirmation)
10. Positive real-money flow (confirmation)
11. Bullish engulfing candle after a short-term downtrend

A scan needs at least one recent event trigger; confirmations alone are never a result. The defaults are a 5-candle recent window, a 260-day lookback and at least 100 valid bars per symbol.

The number of confirmations is not a probability of profit and not investment advice.

## Architecture

```text
Admin UI (Razor Pages)
        |
        v
In-memory command queue
        |
        v
Ingestion orchestration
        |
        +--> Symbols snapshot --> Queue seeder
        +--> Indicators snapshot
        +--> History queue processor
                         |
                         v
                 External market API
                         |
                         v
                    SQL Server
```

| Project | Role |
| --- | --- |
| `StockMarketData.Domain` | Entities and persistent enums |
| `StockMarketData.Application` | Ingestion logic, queue seeding and processing, dashboard models, pattern scanner |
| `StockMarketData.Infrastructure` | EF Core, SQL Server, HttpClient, database bootstrap |
| `StockMarketData.Api` | Admin panel, background commands, daily scheduler |
| `StockMarketData.Worker` | Headless Quartz-based runner for deployments without the UI (disabled by default) |

More detail: [docs/Architecture.md](docs/Architecture.md) (Persian) and [docs/DatabaseBootstrap.md](docs/DatabaseBootstrap.md). Per-version change notes are in [docs/release-notes](docs/release-notes).

## Getting started

Requirements: the .NET SDK pinned in `global.json` (10.0.x) and a SQL Server instance you can create a database on.

1. Point `ConnectionStrings:StockMarketDb` in `src/StockMarketData.Api/appsettings.json` at your SQL Server. The default targets a local server.
2. Store the market-data API token in user secrets. The Api and the Worker share one `UserSecretsId`:

   ```powershell
   ./scripts/set-secrets.ps1 -Token "<your token>"
   ```

3. Run the panel:

   ```powershell
   dotnet run --project src/StockMarketData.Api
   ```

   It opens at `https://localhost:7243/admin` or `http://localhost:5184/admin`.
4. Press the daily-pipeline button on the dashboard.

`./scripts/verify-project.ps1` restores, builds and checks the packages for known vulnerabilities.

## Scheduling

The Api runs the pipeline every day at 15:10 Iran time while it is running. This is configured in `src/StockMarketData.Api/appsettings.json`:

```json
"DailyScheduler": {
  "Enabled": true,
  "IranHour": 15,
  "IranMinute": 10,
  "RunOnStartupAfterScheduledTime": false
}
```

If the Api was not running at that time, start the pipeline from the dashboard.

## Author

Mehran Farashahi — [github.com/Mehinator](https://github.com/Mehinator)
