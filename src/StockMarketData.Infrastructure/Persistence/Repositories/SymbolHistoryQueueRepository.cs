using System.Data;
using Microsoft.EntityFrameworkCore;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models;
using StockMarketData.Domain.Entities.Ingestion;
using StockMarketData.Domain.Enums;

namespace StockMarketData.Infrastructure.Persistence.Repositories;

public sealed class SymbolHistoryQueueRepository(
    StockMarketDbContext dbContext) : ISymbolHistoryQueueRepository
{
    public async Task<QueueSeedResult> UpsertSymbolsAsync(
        IReadOnlyCollection<SymbolDescriptor> symbols,
        int historyDays,
        CancellationToken cancellationToken)
    {
        if (historyDays is < 1 or > 250)
        {
            throw new ArgumentOutOfRangeException(
                nameof(historyDays),
                "تعداد روز تاریخچه باید بین 1 تا 250 باشد.");
        }

        var executionStrategy = dbContext.Database.CreateExecutionStrategy();

        return await executionStrategy.ExecuteAsync(async () =>
        {
            dbContext.ChangeTracker.Clear();

            await using var transaction = await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            var existingItems = await dbContext.SymbolHistoryQueues
                .ToListAsync(cancellationToken);

            var byName = existingItems.ToDictionary(
                x => x.SymbolName,
                StringComparer.Ordinal);

            var byInstanceCode = existingItems
                .Where(x => x.InstanceCode.HasValue)
                .ToDictionary(x => x.InstanceCode!.Value);

            var inserted = 0;
            var updated = 0;
            var skipped = 0;
            var now = DateTimeOffset.UtcNow;

            foreach (var descriptor in symbols)
            {
                var symbolName = descriptor.SymbolName.Trim();
                if (string.IsNullOrWhiteSpace(symbolName) || symbolName.Length > 100)
                {
                    skipped++;
                    continue;
                }

                var fullName = string.IsNullOrWhiteSpace(descriptor.FullName)
                    ? null
                    : descriptor.FullName.Trim();

                if (fullName?.Length > 300)
                {
                    fullName = fullName[..300];
                }

                SymbolHistoryQueue? entity = null;

                if (descriptor.InstanceCode.HasValue)
                {
                    byInstanceCode.TryGetValue(descriptor.InstanceCode.Value, out entity);
                }

                entity ??= byName.GetValueOrDefault(symbolName);

                if (entity is null)
                {
                    entity = new SymbolHistoryQueue
                    {
                        SymbolName = symbolName,
                        InstanceCode = descriptor.InstanceCode,
                        FullName = fullName,
                        QueueStatus = SymbolHistoryQueueStatus.Pending,
                        HistoryDays = (short)historyDays,
                        CreatedAtUtc = now,
                        UpdatedAtUtc = now
                    };

                    dbContext.SymbolHistoryQueues.Add(entity);
                    existingItems.Add(entity);
                    byName[symbolName] = entity;

                    if (descriptor.InstanceCode.HasValue)
                    {
                        byInstanceCode[descriptor.InstanceCode.Value] = entity;
                    }

                    inserted++;
                    continue;
                }

                if (byName.TryGetValue(symbolName, out var nameOwner) &&
                    !ReferenceEquals(nameOwner, entity))
                {
                    skipped++;
                    continue;
                }

                if (descriptor.InstanceCode.HasValue &&
                    byInstanceCode.TryGetValue(descriptor.InstanceCode.Value, out var codeOwner) &&
                    !ReferenceEquals(codeOwner, entity))
                {
                    skipped++;
                    continue;
                }

                var changed = false;

                if (!string.Equals(entity.SymbolName, symbolName, StringComparison.Ordinal))
                {
                    byName.Remove(entity.SymbolName);
                    entity.SymbolName = symbolName;
                    byName[symbolName] = entity;
                    changed = true;
                }

                if (entity.InstanceCode != descriptor.InstanceCode && descriptor.InstanceCode.HasValue)
                {
                    if (entity.InstanceCode.HasValue)
                    {
                        byInstanceCode.Remove(entity.InstanceCode.Value);
                    }

                    entity.InstanceCode = descriptor.InstanceCode;
                    byInstanceCode[descriptor.InstanceCode.Value] = entity;
                    changed = true;
                }

                if (!string.Equals(entity.FullName, fullName, StringComparison.Ordinal))
                {
                    entity.FullName = fullName;
                    changed = true;
                }

                if (entity.HistoryDays != historyDays)
                {
                    entity.HistoryDays = (short)historyDays;
                    changed = true;
                }

                if (changed)
                {
                    entity.UpdatedAtUtc = now;
                    updated++;
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new QueueSeedResult(
                true,
                symbols.Count,
                inserted,
                updated,
                skipped,
                "صف نمادها با موفقیت به‌روزرسانی شد.");
        });
    }

    public Task<int> ResetStaleProcessingAsync(
        DateTimeOffset staleBeforeUtc,
        CancellationToken cancellationToken) =>
        dbContext.SymbolHistoryQueues
            .Where(x =>
                x.QueueStatus == SymbolHistoryQueueStatus.Processing &&
                x.LastAttemptAtUtc < staleBeforeUtc)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.QueueStatus, SymbolHistoryQueueStatus.RetryPending)
                    .SetProperty(x => x.NextAttemptAtUtc, DateTimeOffset.UtcNow)
                    .SetProperty(x => x.LastError, "پردازش قبلی ناتمام مانده بود و برای تلاش مجدد آزاد شد.")
                    .SetProperty(x => x.UpdatedAtUtc, DateTimeOffset.UtcNow),
                cancellationToken);

    public async Task<SymbolHistoryQueueClaim?> ClaimNextAsync(
        DateTimeOffset nowUtc,
        int maxAttempts,
        CancellationToken cancellationToken)
    {
        var executionStrategy = dbContext.Database.CreateExecutionStrategy();

        return await executionStrategy.ExecuteAsync(async () =>
        {
            dbContext.ChangeTracker.Clear();

            await using var transaction = await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            var entity = await dbContext.SymbolHistoryQueues
                .Where(x =>
                    x.AttemptCount < maxAttempts &&
                    (x.QueueStatus == SymbolHistoryQueueStatus.Pending ||
                     (x.QueueStatus == SymbolHistoryQueueStatus.RetryPending &&
                      (x.NextAttemptAtUtc == null || x.NextAttemptAtUtc <= nowUtc))))
                .OrderByDescending(x => x.Priority)
                .ThenBy(x => x.NextAttemptAtUtc)
                .ThenBy(x => x.SymbolHistoryQueueId)
                .FirstOrDefaultAsync(cancellationToken);

            if (entity is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return null;
            }

            entity.QueueStatus = SymbolHistoryQueueStatus.Processing;
            entity.AttemptCount++;
            entity.LastAttemptAtUtc = nowUtc;
            entity.NextAttemptAtUtc = null;
            entity.LastError = null;
            entity.UpdatedAtUtc = nowUtc;

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new SymbolHistoryQueueClaim(
                entity.SymbolHistoryQueueId,
                entity.SymbolName,
                entity.InstanceCode,
                entity.FullName,
                entity.HistoryDays,
                entity.AttemptCount);
        });
    }

    public async Task CompleteAsync(
        long symbolHistoryQueueId,
        long apiResponseId,
        int? httpStatusCode,
        DateTimeOffset completedAtUtc,
        CancellationToken cancellationToken)
    {
        var entity = await dbContext.SymbolHistoryQueues
            .SingleAsync(x => x.SymbolHistoryQueueId == symbolHistoryQueueId, cancellationToken);

        entity.QueueStatus = SymbolHistoryQueueStatus.Completed;
        entity.CompletedAtUtc = completedAtUtc;
        entity.NextAttemptAtUtc = null;
        entity.LastHttpStatusCode = httpStatusCode;
        entity.LastApiResponseId = apiResponseId;
        entity.LastError = null;
        entity.UpdatedAtUtc = completedAtUtc;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task FailAsync(
    long symbolHistoryQueueId,
    long? apiResponseId,
    int? httpStatusCode,
    string errorMessage,
    DateTimeOffset nowUtc,
    int maxAttempts,
    TimeSpan retryDelay,
    CancellationToken cancellationToken)
    {
        var entity = await dbContext.SymbolHistoryQueues
            .SingleAsync(
                x => x.SymbolHistoryQueueId == symbolHistoryQueueId,
                cancellationToken);

        var isFinalFailure =
            entity.AttemptCount >= maxAttempts;

        entity.QueueStatus = isFinalFailure
            ? SymbolHistoryQueueStatus.Failed
            : SymbolHistoryQueueStatus.RetryPending;

        DateTimeOffset? nextAttemptAtUtc = isFinalFailure
            ? null
            : nowUtc.Add(retryDelay);

        entity.NextAttemptAtUtc = nextAttemptAtUtc;
        entity.LastHttpStatusCode = httpStatusCode;
        entity.LastApiResponseId = apiResponseId;
        entity.LastError = Truncate(errorMessage, 2000);
        entity.UpdatedAtUtc = nowUtc;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ReleaseClaimAsync(
        long symbolHistoryQueueId,
        CancellationToken cancellationToken)
    {
        var entity = await dbContext.SymbolHistoryQueues
            .SingleAsync(x => x.SymbolHistoryQueueId == symbolHistoryQueueId, cancellationToken);

        if (entity.QueueStatus == SymbolHistoryQueueStatus.Processing)
        {
            entity.QueueStatus = SymbolHistoryQueueStatus.Pending;
            entity.AttemptCount = (short)Math.Max(0, entity.AttemptCount - 1);
            entity.LastAttemptAtUtc = null;
            entity.NextAttemptAtUtc = null;
            entity.LastError = null;
            entity.UpdatedAtUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public Task<int> RetryFailedAsync(CancellationToken cancellationToken) =>
        dbContext.SymbolHistoryQueues
            .Where(x =>
                x.QueueStatus == SymbolHistoryQueueStatus.Failed ||
                x.QueueStatus == SymbolHistoryQueueStatus.RetryPending)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.QueueStatus, SymbolHistoryQueueStatus.Pending)
                    .SetProperty(x => x.AttemptCount, (short)0)
                    .SetProperty(x => x.NextAttemptAtUtc, (DateTimeOffset?)null)
                    .SetProperty(x => x.LastError, (string?)null)
                    .SetProperty(x => x.UpdatedAtUtc, DateTimeOffset.UtcNow),
                cancellationToken);

    public async Task<QueueStatusCounts> GetCountsAsync(
        CancellationToken cancellationToken)
    {
        var groups = await dbContext.SymbolHistoryQueues
            .AsNoTracking()
            .GroupBy(x => x.QueueStatus)
            .Select(x => new { Status = x.Key, Count = x.Count() })
            .ToListAsync(cancellationToken);

        var counts = groups.ToDictionary(x => x.Status, x => x.Count);

        return new QueueStatusCounts(
            counts.GetValueOrDefault(SymbolHistoryQueueStatus.Pending),
            counts.GetValueOrDefault(SymbolHistoryQueueStatus.Processing),
            counts.GetValueOrDefault(SymbolHistoryQueueStatus.Completed),
            counts.GetValueOrDefault(SymbolHistoryQueueStatus.RetryPending),
            counts.GetValueOrDefault(SymbolHistoryQueueStatus.Failed));
    }

    public async Task<PagedResult<QueueItemSummary>> GetPageAsync(
        int pageNumber,
        int pageSize,
        SymbolHistoryQueueStatus? status,
        string? search,
        CancellationToken cancellationToken)
    {
        var query = dbContext.SymbolHistoryQueues.AsNoTracking();

        if (status.HasValue)
        {
            query = query.Where(x => x.QueueStatus == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim();
            query = query.Where(x =>
                x.SymbolName.Contains(normalizedSearch) ||
                (x.FullName != null && x.FullName.Contains(normalizedSearch)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var entities = await query
            .OrderBy(x => x.QueueStatus)
            .ThenByDescending(x => x.Priority)
            .ThenBy(x => x.SymbolHistoryQueueId)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = entities
            .Select(x => new QueueItemSummary(
                x.SymbolHistoryQueueId,
                x.SymbolName,
                x.InstanceCode,
                x.FullName,
                GetStatusTitle(x.QueueStatus),
                x.Priority,
                x.HistoryDays,
                x.AttemptCount,
                x.LastAttemptAtUtc,
                x.NextAttemptAtUtc,
                x.CompletedAtUtc,
                x.LastHttpStatusCode,
                x.LastError))
            .ToArray();

        return new PagedResult<QueueItemSummary>(items, pageNumber, pageSize, totalCount);
    }

    private static string GetStatusTitle(SymbolHistoryQueueStatus status) => status switch
    {
        SymbolHistoryQueueStatus.Pending => "در انتظار",
        SymbolHistoryQueueStatus.Processing => "در حال پردازش",
        SymbolHistoryQueueStatus.Completed => "تکمیل‌شده",
        SymbolHistoryQueueStatus.RetryPending => "در انتظار تلاش مجدد",
        SymbolHistoryQueueStatus.Failed => "ناموفق",
        _ => status.ToString()
    };

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
