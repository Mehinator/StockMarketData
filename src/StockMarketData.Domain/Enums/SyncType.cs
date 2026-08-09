namespace StockMarketData.Domain.Enums;

public enum SyncType : byte
{
    Symbols = 1,
    SymbolHistory = 2,
    Indicators = 3,
    QueueSeed = 4,
    QueueProcess = 5,
    DailyPipeline = 6,
    MarketDay = 7
}
