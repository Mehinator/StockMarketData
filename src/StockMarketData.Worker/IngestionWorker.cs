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
            logger.LogInformation("Worker غیرفعال است. برای اجرا Worker:Enabled را true کنید.");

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
            switch (_options.Operation.Trim().ToLowerInvariant())
            {
                case "symbols":
                    await LogResultAsync(await ExecuteInScopeAsync(
                        service => service.ImportSymbolsDailyAsync(stoppingToken)));
                    break;

                case "indicators":
                    await LogResultAsync(await ExecuteInScopeAsync(
                        service => service.ImportIndicatorsDailyAsync(stoppingToken)));
                    break;

                case "history":
                    var symbols = _options.Symbols
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .Select(x => x.Trim())
                        .Distinct(StringComparer.Ordinal)
                        .ToArray();

                    if (symbols.Length == 0)
                    {
                        throw new InvalidOperationException("برای عملیات History حداقل یک نماد در Worker:Symbols وارد کنید.");
                    }

                    foreach (var symbol in symbols)
                    {
                        stoppingToken.ThrowIfCancellationRequested();

                        var result = await ExecuteInScopeAsync(
                            service => service.ImportSymbolHistoryRawAsync(
                                symbol,
                                _options.HistoryDays,
                                stoppingToken));

                        await LogResultAsync(result);

                        if (result.QuotaExceeded)
                        {
                            logger.LogWarning("به علت تکمیل سهمیه داخلی، پردازش نمادهای باقی‌مانده متوقف شد.");
                            break;
                        }
                    }
                    break;

                default:
                    throw new InvalidOperationException(
                        "Worker:Operation فقط می‌تواند Symbols، Indicators یا History باشد.");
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

    private async Task<IngestionResult> ExecuteInScopeAsync(
        Func<IIngestionService, Task<IngestionResult>> action)
    {
        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var ingestionService = scope.ServiceProvider.GetRequiredService<IIngestionService>();
        return await action(ingestionService);
    }

    private Task LogResultAsync(IngestionResult result)
    {
        if (result.Succeeded)
        {
            logger.LogInformation(
                "عملیات موفق بود. SyncRunId={SyncRunId}, StoredRecordId={StoredRecordId}, StatusCode={StatusCode}",
                result.SyncRunId,
                result.StoredRecordId,
                result.HttpStatusCode);
        }
        else
        {
            logger.LogWarning(
                "عملیات ناموفق بود. QuotaExceeded={QuotaExceeded}, SyncRunId={SyncRunId}, Message={Message}",
                result.QuotaExceeded,
                result.SyncRunId,
                result.Message);
        }

        return Task.CompletedTask;
    }
}
