namespace StockMarketData.Application.Models;

public sealed record AdminDashboardSnapshot(
    ApiQuotaStatus Quota,
    QueueStatusCounts QueueCounts,
    int UnparsedHistoryResponseCount,
    IReadOnlyList<SyncRunSummary> LatestRuns,
    DateTimeOffset GeneratedAtIran);
