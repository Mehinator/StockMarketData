namespace StockMarketData.Api.Admin;

public enum AdminOperationType
{
    SyncMarketRange,
    SyncMarketThroughToday,
    SymbolsAndSeed,
    Indicators,
    SeedQueue,
    ProcessHistoryQueue,
    ParseHistory,
    DailyPipeline,
    RetryFailed
}
