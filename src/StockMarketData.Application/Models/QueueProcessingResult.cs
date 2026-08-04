namespace StockMarketData.Application.Models;

public sealed record QueueProcessingResult(
    bool Succeeded,
    bool QuotaExceeded,
    int ClaimedCount,
    int CompletedCount,
    int RetryPendingCount,
    int FailedCount,
    string Message);
