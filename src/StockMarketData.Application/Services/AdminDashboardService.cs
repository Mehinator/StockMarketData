using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models;
using StockMarketData.Application.Utilities;
using StockMarketData.Domain.Enums;

namespace StockMarketData.Application.Services;

public sealed class AdminDashboardService(
    IAdminDashboardRepository dashboardRepository,
    ISymbolHistoryQueueRepository queueRepository,
    IHistoryParsingRepository historyParsingRepository) : IAdminDashboardService
{
    public async Task<AdminDashboardSnapshot> GetDashboardAsync(
        CancellationToken cancellationToken)
    {
        var iranNow = IranClock.GetIranNow();
        var usageDate = DateOnly.FromDateTime(iranNow.DateTime);

        // هر سه Repository از یک DbContext Scoped استفاده می‌کنند؛ اجرای هم‌زمان روی DbContext مجاز نیست.
        var quota = await dashboardRepository.GetQuotaStatusAsync(usageDate, cancellationToken);
        var counts = await queueRepository.GetCountsAsync(cancellationToken);
        var unparsedCount = await historyParsingRepository.GetPendingCountAsync(cancellationToken);
        var runs = await dashboardRepository.GetLatestRunsAsync(12, cancellationToken);

        return new AdminDashboardSnapshot(
            quota,
            counts,
            unparsedCount,
            runs,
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
