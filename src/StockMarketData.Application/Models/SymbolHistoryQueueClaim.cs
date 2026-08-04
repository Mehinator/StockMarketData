namespace StockMarketData.Application.Models;

public sealed record SymbolHistoryQueueClaim(
    long SymbolHistoryQueueId,
    string SymbolName,
    long? InstanceCode,
    string? FullName,
    int HistoryDays,
    int AttemptCount);
