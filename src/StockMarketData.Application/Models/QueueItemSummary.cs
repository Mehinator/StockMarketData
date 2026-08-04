namespace StockMarketData.Application.Models;

public sealed record QueueItemSummary(
    long SymbolHistoryQueueId,
    string SymbolName,
    long? InstanceCode,
    string? FullName,
    string Status,
    int Priority,
    int HistoryDays,
    int AttemptCount,
    DateTimeOffset? LastAttemptAtUtc,
    DateTimeOffset? NextAttemptAtUtc,
    DateTimeOffset? CompletedAtUtc,
    int? LastHttpStatusCode,
    string? LastError);
