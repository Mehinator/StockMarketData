using Microsoft.EntityFrameworkCore;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Domain.Entities.Ingestion;
using StockMarketData.Domain.Enums;

namespace StockMarketData.Infrastructure.Persistence.Repositories;

public sealed class SyncRunRepository(StockMarketDbContext dbContext) : ISyncRunRepository
{
    public async Task<long> StartAsync(SyncType syncType, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var syncRun = new SyncRun
        {
            SyncType = syncType,
            Status = SyncRunStatus.Running,
            StartedAtUtc = now,
            CreatedAtUtc = now
        };

        dbContext.SyncRuns.Add(syncRun);
        await dbContext.SaveChangesAsync(cancellationToken);
        return syncRun.SyncRunId;
    }

    public Task CompleteAsync(long syncRunId, int requestCount, CancellationToken cancellationToken) =>
        UpdateStatusAsync(syncRunId, SyncRunStatus.Succeeded, null, requestCount, cancellationToken);

    public Task FailAsync(long syncRunId, string errorMessage, int requestCount, CancellationToken cancellationToken) =>
        UpdateStatusAsync(syncRunId, SyncRunStatus.Failed, errorMessage, requestCount, cancellationToken);

    private async Task UpdateStatusAsync(
        long syncRunId,
        SyncRunStatus status,
        string? errorMessage,
        int requestCount,
        CancellationToken cancellationToken)
    {
        var syncRun = await dbContext.SyncRuns.SingleAsync(x => x.SyncRunId == syncRunId, cancellationToken);
        syncRun.Status = status;
        syncRun.ErrorMessage = errorMessage?.Length > 4000 ? errorMessage[..4000] : errorMessage;
        syncRun.RequestCount = requestCount;
        syncRun.FailedRowCount = status == SyncRunStatus.Failed ? 1 : 0;
        syncRun.FinishedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
