using System.Data;
using Microsoft.EntityFrameworkCore;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models;

namespace StockMarketData.Infrastructure.Persistence.Repositories;

public sealed class SchedulerMonitoringRepository(
    StockMarketDbContext dbContext) : ISchedulerMonitoringRepository
{
    public Task UpsertWorkerHeartbeatAsync(
        WorkerHeartbeatUpdate update,
        CancellationToken cancellationToken)
    {
        var status = (byte)update.Status;
        var lastError = Limit(update.LastError, 4000);

        return dbContext.Database.ExecuteSqlInterpolatedAsync($$"""
            UPDATE Ingestion.t_WorkerHeartbeat
            SET
                 InstanceId = {{update.InstanceId}}
                ,ProcessId = {{update.ProcessId}}
                ,EnvironmentName = {{update.EnvironmentName}}
                ,Status = {{status}}
                ,StartedAtUtc = {{update.StartedAtUtc}}
                ,LastHeartbeatAtUtc = {{update.LastHeartbeatAtUtc}}
                ,Version = {{update.Version}}
                ,LastError = {{lastError}}
                ,UpdatedAtUtc = {{update.LastHeartbeatAtUtc}}
            WHERE WorkerName = {{update.WorkerName}}
              AND MachineName = {{update.MachineName}};

            IF @@ROWCOUNT = 0
            BEGIN
                INSERT INTO Ingestion.t_WorkerHeartbeat
                (
                     WorkerName
                    ,MachineName
                    ,InstanceId
                    ,ProcessId
                    ,EnvironmentName
                    ,Status
                    ,StartedAtUtc
                    ,LastHeartbeatAtUtc
                    ,Version
                    ,LastError
                    ,UpdatedAtUtc
                )
                VALUES
                (
                     {{update.WorkerName}}
                    ,{{update.MachineName}}
                    ,{{update.InstanceId}}
                    ,{{update.ProcessId}}
                    ,{{update.EnvironmentName}}
                    ,{{status}}
                    ,{{update.StartedAtUtc}}
                    ,{{update.LastHeartbeatAtUtc}}
                    ,{{update.Version}}
                    ,{{lastError}}
                    ,{{update.LastHeartbeatAtUtc}}
                );
            END;
            """, cancellationToken);
    }

    public Task UpsertScheduledJobAsync(
        ScheduledJobScheduleUpdate update,
        CancellationToken cancellationToken)
    {
        var initialStatus = (byte)update.InitialStatus;

        return dbContext.Database.ExecuteSqlInterpolatedAsync($$"""
            UPDATE Ingestion.t_ScheduledJobStatus
            SET
                 TriggerName = {{update.TriggerName}}
                ,TriggerGroup = {{update.TriggerGroup}}
                ,CronExpression = {{update.CronExpression}}
                ,TimeZoneId = {{update.TimeZoneId}}
                ,PreviousFireTimeUtc = {{update.PreviousFireTimeUtc}}
                ,NextFireTimeUtc = {{update.NextFireTimeUtc}}
                ,UpdatedAtUtc = {{update.UpdatedAtUtc}}
            WHERE SchedulerName = {{update.SchedulerName}}
              AND JobName = {{update.JobName}}
              AND JobGroup = {{update.JobGroup}};

            IF @@ROWCOUNT = 0
            BEGIN
                INSERT INTO Ingestion.t_ScheduledJobStatus
                (
                     SchedulerName
                    ,JobName
                    ,JobGroup
                    ,TriggerName
                    ,TriggerGroup
                    ,Status
                    ,CronExpression
                    ,TimeZoneId
                    ,PreviousFireTimeUtc
                    ,NextFireTimeUtc
                    ,UpdatedAtUtc
                )
                VALUES
                (
                     {{update.SchedulerName}}
                    ,{{update.JobName}}
                    ,{{update.JobGroup}}
                    ,{{update.TriggerName}}
                    ,{{update.TriggerGroup}}
                    ,{{initialStatus}}
                    ,{{update.CronExpression}}
                    ,{{update.TimeZoneId}}
                    ,{{update.PreviousFireTimeUtc}}
                    ,{{update.NextFireTimeUtc}}
                    ,{{update.UpdatedAtUtc}}
                );
            END;
            """, cancellationToken);
    }

    public Task MarkJobStartedAsync(
        string schedulerName,
        string jobName,
        string jobGroup,
        DateTimeOffset startedAtUtc,
        DateTimeOffset? previousFireTimeUtc,
        DateTimeOffset? nextFireTimeUtc,
        CancellationToken cancellationToken)
    {
        var status = (byte)ScheduledJobRuntimeStatus.Running;

        return dbContext.Database.ExecuteSqlInterpolatedAsync($$"""
            UPDATE Ingestion.t_ScheduledJobStatus
            SET
                 Status = {{status}}
                ,PreviousFireTimeUtc = {{previousFireTimeUtc}}
                ,NextFireTimeUtc = {{nextFireTimeUtc}}
                ,LastStartedAtUtc = {{startedAtUtc}}
                ,LastFinishedAtUtc = NULL
                ,LastDurationMilliseconds = NULL
                ,LastResult = NULL
                ,LastError = NULL
                ,UpdatedAtUtc = {{startedAtUtc}}
            WHERE SchedulerName = {{schedulerName}}
              AND JobName = {{jobName}}
              AND JobGroup = {{jobGroup}};
            """, cancellationToken);
    }

    public Task MarkJobFinishedAsync(
        string schedulerName,
        string jobName,
        string jobGroup,
        ScheduledJobRuntimeStatus status,
        DateTimeOffset finishedAtUtc,
        long durationMilliseconds,
        string? result,
        string? error,
        CancellationToken cancellationToken)
    {
        if (status is not ScheduledJobRuntimeStatus.Success and
            not ScheduledJobRuntimeStatus.Failed)
        {
            throw new ArgumentOutOfRangeException(
                nameof(status),
                "Finished job status must be Success or Failed.");
        }

        var statusValue = (byte)status;
        var safeResult = Limit(result, 2000);
        var safeError = Limit(error, 4000);

        return dbContext.Database.ExecuteSqlInterpolatedAsync($$"""
            UPDATE Ingestion.t_ScheduledJobStatus
            SET
                 Status = {{statusValue}}
                ,LastFinishedAtUtc = {{finishedAtUtc}}
                ,LastDurationMilliseconds = {{durationMilliseconds}}
                ,LastResult = {{safeResult}}
                ,LastError = {{safeError}}
                ,UpdatedAtUtc = {{finishedAtUtc}}
            WHERE SchedulerName = {{schedulerName}}
              AND JobName = {{jobName}}
              AND JobGroup = {{jobGroup}};
            """, cancellationToken);
    }

    public async Task<SchedulerMonitoringSnapshot> GetSnapshotAsync(
        DateTimeOffset utcNow,
        TimeSpan offlineAfter,
        CancellationToken cancellationToken)
    {
        var connection = dbContext.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;

        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            WorkerHeartbeatSummary? worker = null;

            await using (var command = connection.CreateCommand())
            {
                command.CommandText = """
                    SELECT TOP (1)
                         WorkerName
                        ,MachineName
                        ,InstanceId
                        ,ProcessId
                        ,EnvironmentName
                        ,Status
                        ,StartedAtUtc
                        ,LastHeartbeatAtUtc
                        ,Version
                        ,LastError
                    FROM Ingestion.t_WorkerHeartbeat
                    ORDER BY LastHeartbeatAtUtc DESC, WorkerHeartbeatId DESC;
                    """;

                await using var reader = await command.ExecuteReaderAsync(cancellationToken);

                if (await reader.ReadAsync(cancellationToken))
                {
                    var status = (WorkerRuntimeStatus)Convert.ToByte(reader.GetValue(5));
                    var lastHeartbeatAtUtc = reader.GetFieldValue<DateTimeOffset>(7);
                    var isOnline =
                        status == WorkerRuntimeStatus.Running &&
                        lastHeartbeatAtUtc >= utcNow.Subtract(offlineAfter) &&
                        lastHeartbeatAtUtc <= utcNow.AddMinutes(5);

                    worker = new WorkerHeartbeatSummary(
                        reader.GetString(0),
                        reader.GetString(1),
                        reader.GetString(2),
                        reader.IsDBNull(3) ? null : reader.GetInt32(3),
                        reader.IsDBNull(4) ? null : reader.GetString(4),
                        status,
                        reader.GetFieldValue<DateTimeOffset>(6),
                        lastHeartbeatAtUtc,
                        reader.IsDBNull(8) ? null : reader.GetString(8),
                        reader.IsDBNull(9) ? null : reader.GetString(9),
                        isOnline);
                }
            }

            var jobs = new List<ScheduledJobStatusSummary>();

            await using (var command = connection.CreateCommand())
            {
                command.CommandText = """
                    SELECT
                         SchedulerName
                        ,JobName
                        ,JobGroup
                        ,TriggerName
                        ,TriggerGroup
                        ,Status
                        ,CronExpression
                        ,TimeZoneId
                        ,PreviousFireTimeUtc
                        ,NextFireTimeUtc
                        ,LastStartedAtUtc
                        ,LastFinishedAtUtc
                        ,LastDurationMilliseconds
                        ,LastResult
                        ,LastError
                    FROM Ingestion.t_ScheduledJobStatus
                    ORDER BY JobGroup, JobName;
                    """;

                await using var reader = await command.ExecuteReaderAsync(cancellationToken);

                while (await reader.ReadAsync(cancellationToken))
                {
                    jobs.Add(new ScheduledJobStatusSummary(
                        reader.GetString(0),
                        reader.GetString(1),
                        reader.GetString(2),
                        reader.IsDBNull(3) ? null : reader.GetString(3),
                        reader.IsDBNull(4) ? null : reader.GetString(4),
                        (ScheduledJobRuntimeStatus)Convert.ToByte(reader.GetValue(5)),
                        reader.IsDBNull(6) ? null : reader.GetString(6),
                        reader.IsDBNull(7) ? null : reader.GetString(7),
                        ReadNullableDateTimeOffset(reader, 8),
                        ReadNullableDateTimeOffset(reader, 9),
                        ReadNullableDateTimeOffset(reader, 10),
                        ReadNullableDateTimeOffset(reader, 11),
                        reader.IsDBNull(12) ? null : reader.GetInt64(12),
                        reader.IsDBNull(13) ? null : reader.GetString(13),
                        reader.IsDBNull(14) ? null : reader.GetString(14)));
                }
            }

            return new SchedulerMonitoringSnapshot(worker, jobs);
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }

    private static DateTimeOffset? ReadNullableDateTimeOffset(
        System.Data.Common.DbDataReader reader,
        int ordinal) =>
        reader.IsDBNull(ordinal)
            ? null
            : reader.GetFieldValue<DateTimeOffset>(ordinal);

    private static string? Limit(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
        {
            return value;
        }

        return value[..maxLength];
    }
}
