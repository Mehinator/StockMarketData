namespace StockMarketData.Domain.Enums;

public enum SymbolHistoryQueueStatus : byte
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    RetryPending = 3,
    Failed = 4
}
