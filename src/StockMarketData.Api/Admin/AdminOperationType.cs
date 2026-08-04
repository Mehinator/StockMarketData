namespace StockMarketData.Api.Admin;

public enum AdminOperationType
{
    SymbolsAndSeed,
    Indicators,
    SeedQueue,
    ProcessHistoryQueue,
    ParseHistory,
    DailyPipeline,
    RetryFailed
}
