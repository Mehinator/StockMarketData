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

    private static string GetSyncTypeTitle(SyncType syncType) => syncType switch
    {
        SyncType.Symbols => "اطلاعات نمادها",
        SyncType.SymbolHistory => "تاریخچه نماد",
        SyncType.Indicators => "اندیکاتورها",
        SyncType.QueueSeed => "ساخت صف",
        SyncType.QueueProcess => "پردازش صف",
        SyncType.DailyPipeline => "Pipeline روزانه",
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
