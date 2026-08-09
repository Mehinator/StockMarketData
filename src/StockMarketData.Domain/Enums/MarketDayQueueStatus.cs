namespace StockMarketData.Domain.Enums;

public enum MarketDayQueueStatus : byte
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Closed = 3,
    RetryPending = 4,
    Failed = 5
}
