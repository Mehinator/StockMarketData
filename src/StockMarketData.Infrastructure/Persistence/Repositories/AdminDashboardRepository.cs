using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models;
using StockMarketData.Domain.Enums;
using StockMarketData.Infrastructure.Options;

namespace StockMarketData.Infrastructure.Persistence.Repositories;

public sealed class AdminDashboardRepository(
    StockMarketDbContext dbContext,
    IOptions<ApiQuotaOptions> options) : IAdminDashboardRepository
{
    private readonly ApiQuotaOptions _options = options.Value;

    public async Task<ApiQuotaStatus> GetQuotaStatusAsync(
        DateOnly usageDate,
        CancellationToken cancellationToken)
    {
        var usage = await dbContext.ApiDailyUsages
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.UsageDate == usageDate, cancellationToken);

        return usage is null
            ? new ApiQuotaStatus(
                usageDate,
                _options.MaximumRequestCount,
                _options.InternalRequestLimit,
                0,
                0,
                0)
            : new ApiQuotaStatus(
                usage.UsageDate,
                usage.MaximumRequestCount,
                usage.InternalRequestLimit,
                usage.ReservedRequestCount,
                usage.UsedRequestCount,
                usage.FailedRequestCount);
    }

    public async Task<IReadOnlyList<SyncRunSummary>> GetLatestRunsAsync(
        int count,
        CancellationToken cancellationToken)
    {
        var runs = await dbContext.SyncRuns
            .AsNoTracking()
            .OrderByDescending(x => x.SyncRunId)
            .Take(count)
            .ToListAsync(cancellationToken);

        return runs
            .Select(x => new SyncRunSummary(
                x.SyncRunId,
                GetSyncTypeTitle(x.SyncType),
                GetStatusTitle(x.Status),
                x.StartedAtUtc,
                x.FinishedAtUtc,
                x.RequestCount,
                x.ErrorMessage))
            .ToArray();
    }


    public async Task<MarketDataOverview> GetMarketDataOverviewAsync(
        CancellationToken cancellationToken)
    {
        var queueCounts = await dbContext.MarketDayQueues
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Tracked = g.Count(),
                Pending = g.Count(x => x.QueueStatus == MarketDayQueueStatus.Pending),
                Processing = g.Count(x => x.QueueStatus == MarketDayQueueStatus.Processing),
                Completed = g.Count(x => x.QueueStatus == MarketDayQueueStatus.Completed),
                Closed = g.Count(x => x.QueueStatus == MarketDayQueueStatus.Closed),
                RetryPending = g.Count(x => x.QueueStatus == MarketDayQueueStatus.RetryPending),
                Failed = g.Count(x => x.QueueStatus == MarketDayQueueStatus.Failed)
            })
            .SingleOrDefaultAsync(cancellationToken);

        var firstCompleted = await dbContext.MarketDayQueues
            .AsNoTracking()
            .Where(x => x.QueueStatus == MarketDayQueueStatus.Completed)
            .OrderBy(x => x.MarketDate)
            .Select(x => new { x.MarketDate, x.MarketDateFa, x.ReceivedRowCount })
            .FirstOrDefaultAsync(cancellationToken);

        var lastCompleted = await dbContext.MarketDayQueues
            .AsNoTracking()
            .Where(x => x.QueueStatus == MarketDayQueueStatus.Completed)
            .OrderByDescending(x => x.MarketDate)
            .Select(x => new { x.MarketDate, x.MarketDateFa, x.ReceivedRowCount })
            .FirstOrDefaultAsync(cancellationToken);

        var rowCount = await dbContext.DailySymbolMarketData
            .AsNoTracking()
            .LongCountAsync(cancellationToken);

        return new MarketDataOverview(
            rowCount,
            queueCounts?.Tracked ?? 0,
            queueCounts?.Pending ?? 0,
            queueCounts?.Processing ?? 0,
            queueCounts?.Completed ?? 0,
            queueCounts?.Closed ?? 0,
            queueCounts?.RetryPending ?? 0,
            queueCounts?.Failed ?? 0,
            firstCompleted?.MarketDate,
            firstCompleted?.MarketDateFa,
            lastCompleted?.MarketDate,
            lastCompleted?.MarketDateFa,
            lastCompleted?.ReceivedRowCount ?? 0);
    }

    private static string GetSyncTypeTitle(SyncType syncType) => syncType switch
    {
        SyncType.Symbols => "اطلاعات نمادها",
        SyncType.SymbolHistory => "تاریخچه نماد",
        SyncType.Indicators => "اندیکاتورها",
        SyncType.QueueSeed => "ساخت صف",
        SyncType.QueueProcess => "پردازش صف",
        SyncType.DailyPipeline => "Pipeline روزانه",
        SyncType.MarketDay => "داده روزانه بازار",
        _ => syncType.ToString()
    };

    private static string GetStatusTitle(SyncRunStatus status) => status switch
    {
        SyncRunStatus.Running => "در حال اجرا",
        SyncRunStatus.Succeeded => "موفق",
        SyncRunStatus.Failed => "ناموفق",
        SyncRunStatus.Cancelled => "لغوشده",
        _ => status.ToString()
    };
}
