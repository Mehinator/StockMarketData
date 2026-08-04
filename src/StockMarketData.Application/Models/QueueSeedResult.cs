namespace StockMarketData.Application.Models;

public sealed record QueueSeedResult(
    bool Succeeded,
    int SourceCount,
    int InsertedCount,
    int UpdatedCount,
    int SkippedCount,
    string Message);
