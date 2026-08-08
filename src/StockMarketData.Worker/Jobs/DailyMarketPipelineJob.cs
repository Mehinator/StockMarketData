using System.Diagnostics;
using Quartz;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models;
using StockMarketData.Application.Services;

namespace StockMarketData.Worker.Jobs;

[DisallowConcurrentExecution]
public sealed class DailyMarketPipelineJob(
    IIngestionOrchestrationService orchestrationService,
    ISchedulerMonitoringRepository monitoringRepository,
    ILogger<DailyMarketPipelineJob> logger) : IJob
{
    public const string SchedulerName = "StockMarketDataScheduler";
    public const string JobName = "DailyMarketPipelineJob";
    public const string JobGroup = "Ingestion";
    public const string TriggerName = "DailyMarketPipelineTrigger";
    public const string TriggerGroup = "Ingestion";

    public async Task Execute(IJobExecutionContext context)
    {
        var startedAtUtc = DateTimeOffset.UtcNow;
        var stopwatch = Stopwatch.StartNew();

        logger.LogInformation(
            "Quartz job started. Job={JobKey}, FireTimeUtc={FireTimeUtc}, NextFireTimeUtc={NextFireTimeUtc}",
            context.JobDetail.Key,
            context.FireTimeUtc,
            context.NextFireTimeUtc);

        await SafeEnsureMonitoringRowAsync(context, startedAtUtc);
        await SafeMarkStartedAsync(context, startedAtUtc);

        try
        {
            var result = await orchestrationService.RunDailyPipelineAsync(
                context.CancellationToken);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(result.Message);
            }

            stopwatch.Stop();

            await SafeMarkFinishedAsync(
                ScheduledJobRuntimeStatus.Success,
                stopwatch.ElapsedMilliseconds,
                result.Message,
                error: null);

            logger.LogInformation(
                "Quartz daily pipeline finished successfully. Message={Message}",
                result.Message);
        }
        catch (OperationCanceledException)
            when (context.CancellationToken.IsCancellationRequested)
        {
            stopwatch.Stop();

            await SafeMarkFinishedAsync(
                ScheduledJobRuntimeStatus.Failed,
                stopwatch.ElapsedMilliseconds,
                result: null,
                error: "Quartz daily pipeline was cancelled.");

            logger.LogInformation("Quartz daily pipeline was cancelled.");
            throw;
        }
        catch (Exception exception)
        {
            stopwatch.Stop();

            await SafeMarkFinishedAsync(
                ScheduledJobRuntimeStatus.Failed,
                stopwatch.ElapsedMilliseconds,
                result: null,
                error: exception.ToString());

            logger.LogError(
                exception,
                "Quartz daily pipeline failed.");
            throw;
        }
    }

    private async Task SafeEnsureMonitoringRowAsync(
        IJobExecutionContext context,
        DateTimeOffset updatedAtUtc)
    {
        try
        {
            var cronTrigger = context.Trigger as ICronTrigger;

            await monitoringRepository.UpsertScheduledJobAsync(
                new ScheduledJobScheduleUpdate(
                    SchedulerName,
                    JobName,
                    JobGroup,
                    context.Trigger.Key.Name,
                    context.Trigger.Key.Group,
                    ScheduledJobRuntimeStatus.Scheduled,
                    cronTrigger?.CronExpressionString,
                    cronTrigger?.TimeZone.Id,
                    context.Trigger.GetPreviousFireTimeUtc(),
                    context.Trigger.GetNextFireTimeUtc(),
                    updatedAtUtc),
                CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Unable to initialize Quartz job monitoring row.");
        }
    }

    private async Task SafeMarkStartedAsync(
        IJobExecutionContext context,
        DateTimeOffset startedAtUtc)
    {
        try
        {
            await monitoringRepository.MarkJobStartedAsync(
                SchedulerName,
                JobName,
                JobGroup,
                startedAtUtc,
                context.Trigger.GetPreviousFireTimeUtc(),
                context.Trigger.GetNextFireTimeUtc(),
                CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Unable to mark Quartz job as running.");
        }
    }

    private async Task SafeMarkFinishedAsync(
        ScheduledJobRuntimeStatus status,
        long durationMilliseconds,
        string? result,
        string? error)
    {
        try
        {
            await monitoringRepository.MarkJobFinishedAsync(
                SchedulerName,
                JobName,
                JobGroup,
                status,
                DateTimeOffset.UtcNow,
                durationMilliseconds,
                result,
                error,
                CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Unable to mark Quartz job as finished. Status={Status}",
                status);
        }
    }
}
