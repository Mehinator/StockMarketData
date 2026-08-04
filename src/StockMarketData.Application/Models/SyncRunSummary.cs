namespace StockMarketData.Application.Models;

public sealed record SyncRunSummary(
    long SyncRunId,
    string SyncType,
    string Status,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? FinishedAtUtc,
    int RequestCount,
    string? ErrorMessage);
