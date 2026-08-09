using System.Data;
using Microsoft.EntityFrameworkCore;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models;
using StockMarketData.Domain.Entities.Ingestion;
using StockMarketData.Domain.Enums;

namespace StockMarketData.Infrastructure.Persistence.Repositories;

public sealed class MarketDayQueueRepository(StockMarketDbContext dbContext)
    : IMarketDayQueueRepository
{
    public async Task SeedAsync(
        IReadOnlyList<MarketDaySeed> days,
        CancellationToken cancellationToken)
    {
        if (days.Count == 0)
        {
            return;
        }

        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            dbContext.ChangeTracker.Clear();

            await using var transaction = await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            var from = days.Min(x => x.MarketDate);
            var to = days.Max(x => x.MarketDate);
            var existingRows = await dbContext.MarketDayQueues
                .Where(x => x.MarketDate >= from && x.MarketDate <= to)
                .ToListAsync(cancellationToken);
            var existingByDate = existingRows.ToDictionary(x => x.MarketDate);

            var now = DateTimeOffset.UtcNow;
            foreach (var day in days)
            {
                if (existingByDate.TryGetValue(day.MarketDate, out var existing))
                {
                    if (day.IsClosed &&
                        existing.QueueStatus is not MarketDayQueueStatus.Completed and not MarketDayQueueStatus.Closed)
                    {
                        existing.QueueStatus = MarketDayQueueStatus.Closed;
                        existing.CompletedAtUtc = now;
                        existing.NextAttemptAtUtc = null;
                        existing.LastError = null;
                        existing.UpdatedAtUtc = now;
                    }

                    continue;
                }

                dbContext.MarketDayQueues.Add(new MarketDayQueue
                {
                    MarketDate = day.MarketDate,
                    MarketDateFa = day.MarketDateFa,
                    QueueStatus = day.IsClosed
                        ? MarketDayQueueStatus.Closed
                        : MarketDayQueueStatus.Pending,
                    AttemptCount = 0,
                    CompletedAtUtc = day.IsClosed ? now : null,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                });
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }

    public Task<DateOnly?> GetLatestTrackedDateAsync(CancellationToken cancellationToken) =>
        dbContext.MarketDayQueues
            .AsNoTracking()
            .Select(x => (DateOnly?)x.MarketDate)
            .MaxAsync(cancellationToken);

    public Task<DateOnly?> GetEarliestIncompleteDateAsync(CancellationToken cancellationToken) =>
        dbContext.MarketDayQueues
            .AsNoTracking()
            .Where(x =>
                x.QueueStatus == MarketDayQueueStatus.Pending ||
                x.QueueStatus == MarketDayQueueStatus.Processing ||
                x.QueueStatus == MarketDayQueueStatus.RetryPending)
            .Select(x => (DateOnly?)x.MarketDate)
            .MinAsync(cancellationToken);

    public async Task<MarketDayQueueClaim?> TryClaimAsync(
        DateOnly marketDate,
        DateTimeOffset nowUtc,
        TimeSpan staleAfter,
        CancellationToken cancellationToken)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            dbContext.ChangeTracker.Clear();

            await using var transaction = await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            var row = await dbContext.MarketDayQueues.SingleOrDefaultAsync(
                x => x.MarketDate == marketDate,
                cancellationToken);

            if (row is null ||
                row.QueueStatus is MarketDayQueueStatus.Completed or MarketDayQueueStatus.Closed or MarketDayQueueStatus.Failed)
            {
                await transaction.CommitAsync(cancellationToken);
                return null;
            }

            if (row.QueueStatus == MarketDayQueueStatus.Processing &&
                row.LastAttemptAtUtc.HasValue &&
                row.LastAttemptAtUtc.Value > nowUtc.Subtract(staleAfter))
            {
                await transaction.CommitAsync(cancellationToken);
                return null;
            }

            if (row.QueueStatus == MarketDayQueueStatus.RetryPending &&
                row.NextAttemptAtUtc.HasValue &&
                row.NextAttemptAtUtc.Value > nowUtc)
            {
                await transaction.CommitAsync(cancellationToken);
                return null;
            }

            row.QueueStatus = MarketDayQueueStatus.Processing;
            row.AttemptCount++;
            row.LastAttemptAtUtc = nowUtc;
            row.NextAttemptAtUtc = null;
            row.LastError = null;
            row.UpdatedAtUtc = nowUtc;

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new MarketDayQueueClaim(
                row.MarketDayQueueId,
                row.MarketDate,
                row.MarketDateFa,
                row.AttemptCount);
        });
    }

    public async Task ReleaseClaimAsync(
        long marketDayQueueId,
        CancellationToken cancellationToken)
    {
        dbContext.ChangeTracker.Clear();
        var row = await dbContext.MarketDayQueues.SingleAsync(
            x => x.MarketDayQueueId == marketDayQueueId,
            cancellationToken);

        if (row.QueueStatus != MarketDayQueueStatus.Processing)
        {
            return;
        }

        row.QueueStatus = MarketDayQueueStatus.Pending;
        if (row.AttemptCount > 0)
        {
            row.AttemptCount--;
        }

        row.LastAttemptAtUtc = null;
        row.NextAttemptAtUtc = null;
        row.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkCompletedAsync(
        long marketDayQueueId,
        long apiResponseId,
        int? httpStatusCode,
        MarketDayParseResult parseResult,
        CancellationToken cancellationToken)
    {
        dbContext.ChangeTracker.Clear();
        var row = await dbContext.MarketDayQueues.SingleAsync(
            x => x.MarketDayQueueId == marketDayQueueId,
            cancellationToken);

        var now = DateTimeOffset.UtcNow;
        row.QueueStatus = MarketDayQueueStatus.Completed;
        row.CompletedAtUtc = now;
        row.NextAttemptAtUtc = null;
        row.LastHttpStatusCode = httpStatusCode;
        row.LastApiResponseId = apiResponseId;
        row.ReceivedRowCount = parseResult.ReceivedRowCount;
        row.InsertedRowCount = parseResult.InsertedRowCount;
        row.UpdatedRowCount = parseResult.UpdatedRowCount;
        row.SkippedRowCount = parseResult.SkippedRowCount;
        row.LastError = null;
        row.UpdatedAtUtc = now;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkFailureAsync(
        long marketDayQueueId,
        long? apiResponseId,
        int? httpStatusCode,
        string errorMessage,
        int maxAttempts,
        DateTimeOffset nextAttemptAtUtc,
        CancellationToken cancellationToken)
    {
        dbContext.ChangeTracker.Clear();
        var row = await dbContext.MarketDayQueues.SingleAsync(
            x => x.MarketDayQueueId == marketDayQueueId,
            cancellationToken);

        row.QueueStatus = row.AttemptCount >= maxAttempts
            ? MarketDayQueueStatus.Failed
            : MarketDayQueueStatus.RetryPending;
        row.LastApiResponseId = apiResponseId;
        row.LastHttpStatusCode = httpStatusCode;
        row.NextAttemptAtUtc = row.QueueStatus == MarketDayQueueStatus.RetryPending
            ? nextAttemptAtUtc
            : null;
        row.LastError = errorMessage.Length <= 2000 ? errorMessage : errorMessage[..2000];
        row.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
