using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Quartz;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models;
using StockMarketData.Application.Options;
using StockMarketData.Worker.Jobs;

namespace StockMarketData.Worker;

public sealed class WorkerMonitoringBackgroundService(
    IServiceScopeFactory scopeFactory,
    ISchedulerFactory schedulerFactory,
    IHostEnvironment hostEnvironment,
    IOptions<MonitoringOptions> monitoringOptions,
    ILogger<WorkerMonitoringBackgroundService> logger) : BackgroundService
{
    public const string WorkerName = "StockMarketData.Worker";
    public const string SchedulerName = "StockMarketDataScheduler";

    private readonly MonitoringOptions _options = monitoringOptions.Value;
    private readonly string _machineName = Environment.MachineName;
    private readonly string _instanceId =
        $"{Environment.MachineName}:{Environment.ProcessId}:{Guid.NewGuid():N}";
    private readonly DateTimeOffset _startedAtUtc = DateTimeOffset.UtcNow;
    private readonly string? _version =
        Assembly.GetEntryAssembly()?.GetName().Version?.ToString();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _options.Validate();

        await SafeWriteHeartbeatAsync(
            WorkerRuntimeStatus.Starting,
            error: null,
            CancellationToken.None);

        var faulted = false;

        try
        {
            await SafeWriteHeartbeatAsync(
                WorkerRuntimeStatus.Running,
                error: null,
                stoppingToken);

            await SafeRefreshQuartzStatusAsync(stoppingToken);

            using var timer = new PeriodicTimer(
                TimeSpan.FromSeconds(_options.HeartbeatIntervalSeconds));

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await SafeWriteHeartbeatAsync(
                    WorkerRuntimeStatus.Running,
                    error: null,
                    stoppingToken);

                await SafeRefreshQuartzStatusAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Normal host shutdown.
        }
        catch (Exception exception)
        {
            faulted = true;
            logger.LogError(exception, "Worker monitoring loop failed.");

            await SafeWriteHeartbeatAsync(
                WorkerRuntimeStatus.Faulted,
                exception.Message,
                CancellationToken.None);

            throw;
        }
        finally
        {
            if (!faulted)
            {
                await SafeWriteHeartbeatAsync(
                    WorkerRuntimeStatus.Stopping,
                    error: null,
                    CancellationToken.None);
            }
        }
    }

    private async Task SafeWriteHeartbeatAsync(
        WorkerRuntimeStatus status,
        string? error,
        CancellationToken cancellationToken)
    {
        try
        {
            var nowUtc = DateTimeOffset.UtcNow;

            await using var scope = scopeFactory.CreateAsyncScope();
            var repository = scope.ServiceProvider
                .GetRequiredService<ISchedulerMonitoringRepository>();

            await repository.UpsertWorkerHeartbeatAsync(
                new WorkerHeartbeatUpdate(
                    WorkerName,
                    _machineName,
                    _instanceId,
                    Environment.ProcessId,
                    hostEnvironment.EnvironmentName,
                    status,
                    _startedAtUtc,
                    nowUtc,
                    _version,
                    error),
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Unable to write worker heartbeat. Status={Status}",
                status);
        }
    }

    private async Task SafeRefreshQuartzStatusAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            var scheduler = await schedulerFactory.GetScheduler(cancellationToken);
            var triggerKey = new TriggerKey(
                DailyMarketPipelineJob.TriggerName,
                DailyMarketPipelineJob.TriggerGroup);

            var trigger = await scheduler.GetTrigger(triggerKey, cancellationToken);
            if (trigger is null)
            {
                logger.LogWarning(
                    "Quartz trigger {TriggerKey} was not found.",
                    triggerKey);
                return;
            }

            var cronTrigger = trigger as ICronTrigger;
            var initialStatus = scheduler.IsStarted && !scheduler.InStandbyMode
                ? ScheduledJobRuntimeStatus.Scheduled
                : ScheduledJobRuntimeStatus.Unknown;

            await using var scope = scopeFactory.CreateAsyncScope();
            var repository = scope.ServiceProvider
                .GetRequiredService<ISchedulerMonitoringRepository>();

            await repository.UpsertScheduledJobAsync(
                new ScheduledJobScheduleUpdate(
                    SchedulerName,
                    DailyMarketPipelineJob.JobName,
                    DailyMarketPipelineJob.JobGroup,
                    trigger.Key.Name,
                    trigger.Key.Group,
                    initialStatus,
                    cronTrigger?.CronExpressionString,
                    cronTrigger?.TimeZone.Id,
                    trigger.GetPreviousFireTimeUtc(),
                    trigger.GetNextFireTimeUtc(),
                    DateTimeOffset.UtcNow),
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Unable to refresh Quartz monitoring status.");
        }
    }
}
