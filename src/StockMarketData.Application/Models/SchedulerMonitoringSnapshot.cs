namespace StockMarketData.Application.Models;

public enum WorkerRuntimeStatus : byte
{
    Starting = 0,
    Running = 1,
    Stopping = 2,
    Faulted = 3
}

public enum ScheduledJobRuntimeStatus : byte
{
    Unknown = 0,
    Scheduled = 1,
    Running = 2,
    Success = 3,
    Failed = 4,
    Paused = 5
}

public sealed record WorkerHeartbeatSummary(
    string WorkerName,
    string MachineName,
    string InstanceId,
    int? ProcessId,
    string? EnvironmentName,
    WorkerRuntimeStatus Status,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset LastHeartbeatAtUtc,
    string? Version,
    string? LastError,
    bool IsOnline);

public sealed record ScheduledJobStatusSummary(
    string SchedulerName,
    string JobName,
    string JobGroup,
    string? TriggerName,
    string? TriggerGroup,
    ScheduledJobRuntimeStatus Status,
    string? CronExpression,
    string? TimeZoneId,
    DateTimeOffset? PreviousFireTimeUtc,
    DateTimeOffset? NextFireTimeUtc,
    DateTimeOffset? LastStartedAtUtc,
    DateTimeOffset? LastFinishedAtUtc,
    long? LastDurationMilliseconds,
    string? LastResult,
    string? LastError);

public sealed record SchedulerMonitoringSnapshot(
    WorkerHeartbeatSummary? Worker,
    IReadOnlyList<ScheduledJobStatusSummary> Jobs);

public sealed record WorkerHeartbeatUpdate(
    string WorkerName,
    string MachineName,
    string InstanceId,
    int? ProcessId,
    string? EnvironmentName,
    WorkerRuntimeStatus Status,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset LastHeartbeatAtUtc,
    string? Version,
    string? LastError);

public sealed record ScheduledJobScheduleUpdate(
    string SchedulerName,
    string JobName,
    string JobGroup,
    string? TriggerName,
    string? TriggerGroup,
    ScheduledJobRuntimeStatus InitialStatus,
    string? CronExpression,
    string? TimeZoneId,
    DateTimeOffset? PreviousFireTimeUtc,
    DateTimeOffset? NextFireTimeUtc,
    DateTimeOffset UpdatedAtUtc);
