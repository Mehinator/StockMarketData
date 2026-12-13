StockMarketData - Database Bootstrap Patch

Purpose
- Create the configured SQL Server database automatically when it does not exist.
- Create the current Ingestion/Market/Analytics schemas and application tables when missing.
- Create Quartz 3.19.1 QRTZ_* tables when none exist.
- Create Worker/Quartz monitoring tables when missing.
- Run before Quartz starts and before the API accepts requests.

Safety
- No DROP, DELETE, TRUNCATE or data reset.
- No automatic ALTER/repair of an existing incompatible table.
- If Quartz tables are only partially present, startup fails intentionally instead of guessing how to repair them.
- A SQL Server instance must already exist and be running.
- First-time database creation requires CREATE DATABASE permission for the configured SQL account/Windows identity.

Configuration
DatabaseBootstrap:
  Enabled: true
  CreateDatabaseIfMissing: true
  CommandTimeoutSeconds: 120
  LockTimeoutSeconds: 60

Concurrency
SQL Server sp_getapplock is used so API and Worker can start at the same time without both trying to bootstrap the database concurrently.
