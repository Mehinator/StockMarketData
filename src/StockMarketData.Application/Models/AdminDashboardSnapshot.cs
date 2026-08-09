namespace StockMarketData.Application.Models;

public sealed record AdminDashboardSnapshot(
    ApiQuotaStatus Quota,
    MarketDataOverview MarketData,
    QueueStatusCounts QueueCounts,
    int UnparsedHistoryResponseCount,
    IReadOnlyList<SyncRunSummary> LatestRuns,
    SchedulerMonitoringSnapshot Monitoring,
    DateTimeOffset GeneratedAtIran);
