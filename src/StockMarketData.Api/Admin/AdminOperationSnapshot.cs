namespace StockMarketData.Api.Admin;

public sealed record AdminOperationSnapshot(
    bool IsRunning,
    string? CurrentOperation,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? FinishedAtUtc,
    bool? LastSucceeded,
    string? LastMessage);
