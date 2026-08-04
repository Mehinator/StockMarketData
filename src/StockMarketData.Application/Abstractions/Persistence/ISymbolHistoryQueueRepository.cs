using StockMarketData.Application.Models;
using StockMarketData.Domain.Enums;

namespace StockMarketData.Application.Abstractions.Persistence;

public interface ISymbolHistoryQueueRepository
{
    Task<QueueSeedResult> UpsertSymbolsAsync(
        IReadOnlyCollection<SymbolDescriptor> symbols,
        int historyDays,
        CancellationToken cancellationToken);

    Task<int> ResetStaleProcessingAsync(
        DateTimeOffset staleBeforeUtc,
        CancellationToken cancellationToken);

    Task<SymbolHistoryQueueClaim?> ClaimNextAsync(
        DateTimeOffset nowUtc,
        int maxAttempts,
        CancellationToken cancellationToken);

    Task CompleteAsync(
        long symbolHistoryQueueId,
        long apiResponseId,
        int? httpStatusCode,
        DateTimeOffset completedAtUtc,
        CancellationToken cancellationToken);

    Task FailAsync(
        long symbolHistoryQueueId,
        long? apiResponseId,
        int? httpStatusCode,
        string errorMessage,
        DateTimeOffset nowUtc,
        int maxAttempts,
        TimeSpan retryDelay,
        CancellationToken cancellationToken);

    Task ReleaseClaimAsync(
        long symbolHistoryQueueId,
        CancellationToken cancellationToken);

    Task<int> RetryFailedAsync(CancellationToken cancellationToken);

    Task<QueueStatusCounts> GetCountsAsync(CancellationToken cancellationToken);

    Task<PagedResult<QueueItemSummary>> GetPageAsync(
        int pageNumber,
        int pageSize,
        SymbolHistoryQueueStatus? status,
        string? search,
        CancellationToken cancellationToken);
}
