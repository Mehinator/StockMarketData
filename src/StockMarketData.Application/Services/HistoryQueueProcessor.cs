using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models;
using StockMarketData.Application.Options;
using StockMarketData.Application.Utilities;

namespace StockMarketData.Application.Services;

public sealed class HistoryQueueProcessor(
    ISymbolHistoryQueueRepository queueRepository,
    IAdminDashboardRepository dashboardRepository,
    IIngestionService ingestionService,
    IOptions<QueueProcessingOptions> options,
    ILogger<HistoryQueueProcessor> logger) : IHistoryQueueProcessor
{
    private readonly QueueProcessingOptions _options = options.Value;

    public async Task<QueueProcessingResult> ProcessAsync(
        CancellationToken cancellationToken)
    {
        ValidateOptions();

        var now = DateTimeOffset.UtcNow;
        await queueRepository.ResetStaleProcessingAsync(
            now.AddMinutes(-_options.StaleProcessingMinutes),
            cancellationToken);

        var iranNow = IranClock.GetIranNow();
        var usageDate = DateOnly.FromDateTime(iranNow.DateTime);
        var quota = await dashboardRepository.GetQuotaStatusAsync(
            usageDate,
            cancellationToken);

        var availableForHistory = Math.Max(
            0,
            quota.RemainingRequestCount - _options.MinimumReserveRequests);
        var processingLimit = Math.Min(
            _options.DailyHistoryLimit,
            availableForHistory);

        if (processingLimit == 0)
        {
            return new QueueProcessingResult(
                true,
                true,
                0,
                0,
                0,
                0,
                "با توجه به سهمیه مصرف‌شده و ذخیره ایمنی، امروز ظرفیتی برای تاریخچه باقی نمانده است.");
        }

        var claimed = 0;
        var completed = 0;
        var retryPending = 0;
        var failed = 0;
        var quotaExceeded = false;

        while (claimed < processingLimit)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var item = await queueRepository.ClaimNextAsync(
                DateTimeOffset.UtcNow,
                _options.MaxAttempts,
                cancellationToken);

            if (item is null)
            {
                break;
            }

            claimed++;

            try
            {
                var result = await ingestionService.ImportSymbolHistoryRawAsync(
                    item.SymbolName,
                    item.HistoryDays,
                    cancellationToken);

                if (result.QuotaExceeded)
                {
                    quotaExceeded = true;
                    await queueRepository.ReleaseClaimAsync(
                        item.SymbolHistoryQueueId,
                        cancellationToken);
                    break;
                }

                if (result.Succeeded && result.StoredRecordId.HasValue)
                {
                    await queueRepository.CompleteAsync(
                        item.SymbolHistoryQueueId,
                        result.StoredRecordId.Value,
                        result.HttpStatusCode,
                        DateTimeOffset.UtcNow,
                        cancellationToken);
                    completed++;

                    if (_options.DelayBetweenRequestsMilliseconds > 0)
                    {
                        await Task.Delay(
                            _options.DelayBetweenRequestsMilliseconds,
                            cancellationToken);
                    }

                    continue;
                }

                await queueRepository.FailAsync(
                    item.SymbolHistoryQueueId,
                    result.StoredRecordId,
                    result.HttpStatusCode,
                    result.Message,
                    DateTimeOffset.UtcNow,
                    _options.MaxAttempts,
                    TimeSpan.FromMinutes(_options.RetryDelayMinutes),
                    cancellationToken);

                if (item.AttemptCount >= _options.MaxAttempts)
                {
                    failed++;
                }
                else
                {
                    retryPending++;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                await queueRepository.ReleaseClaimAsync(
                    item.SymbolHistoryQueueId,
                    CancellationToken.None);
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "پردازش تاریخچه نماد {SymbolName} با خطا مواجه شد.",
                    item.SymbolName);

                await queueRepository.FailAsync(
                    item.SymbolHistoryQueueId,
                    null,
                    null,
                    exception.Message,
                    DateTimeOffset.UtcNow,
                    _options.MaxAttempts,
                    TimeSpan.FromMinutes(_options.RetryDelayMinutes),
                    cancellationToken);

                if (item.AttemptCount >= _options.MaxAttempts)
                {
                    failed++;
                }
                else
                {
                    retryPending++;
                }
            }

            if (_options.DelayBetweenRequestsMilliseconds > 0)
            {
                await Task.Delay(
                    _options.DelayBetweenRequestsMilliseconds,
                    cancellationToken);
            }
        }

        var succeeded = failed == 0 && !quotaExceeded;
        var message = quotaExceeded
            ? $"پردازش صف به سقف سهمیه امروز رسید. تکمیل‌شده: {completed}."
            : $"پردازش صف پایان یافت. دریافت‌شده: {claimed}، موفق: {completed}، در انتظار تلاش مجدد: {retryPending}، ناموفق نهایی: {failed}.";

        return new QueueProcessingResult(
            succeeded,
            quotaExceeded,
            claimed,
            completed,
            retryPending,
            failed,
            message);
    }

    public Task<int> RetryFailedAsync(CancellationToken cancellationToken) =>
        queueRepository.RetryFailedAsync(cancellationToken);

    private void ValidateOptions()
    {
        if (_options.DailyHistoryLimit <= 0)
        {
            throw new InvalidOperationException(
                "QueueProcessing:DailyHistoryLimit باید بزرگ‌تر از صفر باشد.");
        }

        if (_options.HistoryDays is < 1 or > 250)
        {
            throw new InvalidOperationException(
                "QueueProcessing:HistoryDays باید بین 1 تا 250 باشد.");
        }

        if (_options.MinimumReserveRequests < 0)
        {
            throw new InvalidOperationException(
                "QueueProcessing:MinimumReserveRequests نمی‌تواند منفی باشد.");
        }

        if (_options.DelayBetweenRequestsMilliseconds < 0)
        {
            throw new InvalidOperationException(
                "QueueProcessing:DelayBetweenRequestsMilliseconds نمی‌تواند منفی باشد.");
        }

        if (_options.MaxAttempts <= 0)
        {
            throw new InvalidOperationException(
                "QueueProcessing:MaxAttempts باید بزرگ‌تر از صفر باشد.");
        }
    }
}
