namespace StockMarketData.Domain.Enums;

public enum SyncRunStatus : byte
{
    Running = 1,
    Succeeded = 2,
    Failed = 3,
    Cancelled = 4
}
