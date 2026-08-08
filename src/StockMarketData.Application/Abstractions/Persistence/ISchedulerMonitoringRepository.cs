using StockMarketData.Application.Models;

namespace StockMarketData.Application.Abstractions.Persistence;

public interface ISchedulerMonitoringRepository
{
    Task UpsertWorkerHeartbeatAsync(
        WorkerHeartbeatUpdate update,
        CancellationToken cancellationToken);

    Task UpsertScheduledJobAsync(
        ScheduledJobScheduleUpdate update,
        CancellationToken cancellationToken);

    Task MarkJobStartedAsync(
        string schedulerName,
        string jobName,
        string jobGroup,
        DateTimeOffset startedAtUtc,
        DateTimeOffset? previousFireTimeUtc,
        DateTimeOffset? nextFireTimeUtc,
        CancellationToken cancellationToken);

    Task MarkJobFinishedAsync(
        string schedulerName,
        string jobName,
        string jobGroup,
        ScheduledJobRuntimeStatus status,
        DateTimeOffset finishedAtUtc,
        long durationMilliseconds,
        string? result,
        string? error,
        CancellationToken cancellationToken);

    Task<SchedulerMonitoringSnapshot> GetSnapshotAsync(
        DateTimeOffset utcNow,
        TimeSpan offlineAfter,
        CancellationToken cancellationToken);
}
