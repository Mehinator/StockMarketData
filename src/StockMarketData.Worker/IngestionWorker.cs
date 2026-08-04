using Microsoft.Extensions.Options;
using StockMarketData.Application.Models;
using StockMarketData.Application.Services;

namespace StockMarketData.Worker;

public sealed class IngestionWorker(
    IServiceScopeFactory serviceScopeFactory,
    IOptions<WorkerOptions> options,
    IHostApplicationLifetime applicationLifetime,
    ILogger<IngestionWorker> logger) : BackgroundService
{
    private readonly WorkerOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            logger.LogInformation(
                "Worker غیرفعال است. عملیات را از پنل وب اجرا کنید یا Worker:Enabled را true کنید.");

            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // توقف عادی سرویس
            }

            return;
        }

        try
        {
            var operation = _options.Operation.Trim().ToLowerInvariant();

            if (operation == "history")
            {
                await RunDirectHistoryAsync(stoppingToken);
                return;
            }

            var result = await ExecuteOrchestrationInScopeAsync(
                operation,
                stoppingToken);

            if (result.Succeeded)
            {
                logger.LogInformation("عملیات موفق بود. Message={Message}", result.Message);
            }
            else
            {
                logger.LogWarning("عملیات ناموفق بود. Message={Message}", result.Message);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("اجرای Worker لغو شد.");
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "اجرای Worker با خطا متوقف شد.");
            Environment.ExitCode = 1;
        }
        finally
        {
            applicationLifetime.StopApplication();
        }
    }

    private async Task<OrchestrationResult> ExecuteOrchestrationInScopeAsync(
        string operation,
        CancellationToken cancellationToken)
    {
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var service = scope.ServiceProvider
            .GetRequiredService<IIngestionOrchestrationService>();

        return operation switch
        {
            "symbols" or "symbolsandseed" =>
                await service.ImportSymbolsAndSeedQueueAsync(cancellationToken),
            "indicators" =>
                await service.ImportIndicatorsAsync(cancellationToken),
            "seedqueue" =>
                await service.SeedQueueAsync(cancellationToken),
            "processqueue" =>
                await service.ProcessHistoryQueueAsync(cancellationToken),
            "dailypipeline" =>
                await service.RunDailyPipelineAsync(cancellationToken),
            _ => throw new InvalidOperationException(
                "Worker:Operation باید یکی از Symbols، Indicators، SeedQueue، ProcessQueue، DailyPipeline یا History باشد.")
        };
    }

    private async Task RunDirectHistoryAsync(CancellationToken cancellationToken)
    {
        var symbols = _options.Symbols
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (symbols.Length == 0)
        {
            throw new InvalidOperationException(
                "برای عملیات History حداقل یک نماد در Worker:Symbols وارد کنید.");
        }

        foreach (var symbol in symbols)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await using var scope = serviceScopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IIngestionService>();
            var result = await service.ImportSymbolHistoryRawAsync(
                symbol,
                _options.HistoryDays,
                cancellationToken);

            LogIngestionResult(result, symbol);

            if (result.QuotaExceeded)
            {
                break;
            }
        }
    }

    private void LogIngestionResult(IngestionResult result, string symbol)
    {
        if (result.Succeeded)
        {
            logger.LogInformation(
                "تاریخچه {Symbol} با موفقیت دریافت شد. SyncRunId={SyncRunId}, ApiResponseId={ApiResponseId}",
                symbol,
                result.SyncRunId,
                result.StoredRecordId);
        }
        else
        {
            logger.LogWarning(
                "دریافت تاریخچه {Symbol} ناموفق بود. QuotaExceeded={QuotaExceeded}, Message={Message}",
                symbol,
                result.QuotaExceeded,
                result.Message);
        }
    }
}
