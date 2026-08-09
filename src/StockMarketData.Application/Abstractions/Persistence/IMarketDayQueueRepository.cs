using StockMarketData.Application.Models;

namespace StockMarketData.Application.Abstractions.Persistence;

public interface IMarketDayQueueRepository
{
    Task SeedAsync(
        IReadOnlyList<MarketDaySeed> days,
        CancellationToken cancellationToken);

    Task<DateOnly?> GetLatestTrackedDateAsync(CancellationToken cancellationToken);
    Task<DateOnly?> GetEarliestIncompleteDateAsync(CancellationToken cancellationToken);

    Task<MarketDayQueueClaim?> TryClaimAsync(
        DateOnly marketDate,
        DateTimeOffset nowUtc,
        TimeSpan staleAfter,
        CancellationToken cancellationToken);

    Task ReleaseClaimAsync(
        long marketDayQueueId,
        CancellationToken cancellationToken);

    Task MarkCompletedAsync(
        long marketDayQueueId,
        long apiResponseId,
        int? httpStatusCode,
        MarketDayParseResult parseResult,
        CancellationToken cancellationToken);

    Task MarkFailureAsync(
        long marketDayQueueId,
        long? apiResponseId,
        int? httpStatusCode,
        string errorMessage,
        int maxAttempts,
        DateTimeOffset nextAttemptAtUtc,
        CancellationToken cancellationToken);
}
