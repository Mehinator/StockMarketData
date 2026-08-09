using Microsoft.Extensions.Options;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models;
using StockMarketData.Application.Options;
using StockMarketData.Application.Utilities;
using StockMarketData.Domain.Enums;

namespace StockMarketData.Application.Services;

public sealed class AdminDashboardService(
    IAdminDashboardRepository dashboardRepository,
    ISymbolHistoryQueueRepository queueRepository,
    IHistoryParsingRepository historyParsingRepository,
    ISchedulerMonitoringRepository schedulerMonitoringRepository,
    IOptions<MonitoringOptions> monitoringOptions) : IAdminDashboardService
{
    private readonly MonitoringOptions _monitoringOptions = monitoringOptions.Value;

    public async Task<AdminDashboardSnapshot> GetDashboardAsync(
        CancellationToken cancellationToken)
    {
        _monitoringOptions.Validate();

        var iranNow = IranClock.GetIranNow();
        var utcNow = DateTimeOffset.UtcNow;
        var usageDate = DateOnly.FromDateTime(iranNow.DateTime);

        // Repositoryها از یک DbContext Scoped استفاده می‌کنند؛ اجرای هم‌زمان روی DbContext مجاز نیست.
        var quota = await dashboardRepository.GetQuotaStatusAsync(usageDate, cancellationToken);
        var marketData = await dashboardRepository.GetMarketDataOverviewAsync(cancellationToken);
        var counts = await queueRepository.GetCountsAsync(cancellationToken);
        var unparsedCount = await historyParsingRepository.GetPendingCountAsync(cancellationToken);
        var runs = await dashboardRepository.GetLatestRunsAsync(12, cancellationToken);
        var monitoring = await schedulerMonitoringRepository.GetSnapshotAsync(
            utcNow,
            TimeSpan.FromSeconds(_monitoringOptions.OfflineAfterSeconds),
            cancellationToken);

        return new AdminDashboardSnapshot(
            quota,
            marketData,
            counts,
            unparsedCount,
            runs,
            monitoring,
            iranNow);
    }

    public Task<PagedResult<QueueItemSummary>> GetQueuePageAsync(
        int pageNumber,
        int pageSize,
        SymbolHistoryQueueStatus? status,
        string? search,
        CancellationToken cancellationToken) =>
        queueRepository.GetPageAsync(
            Math.Max(1, pageNumber),
            Math.Clamp(pageSize, 10, 200),
            status,
            search,
            cancellationToken);
}
