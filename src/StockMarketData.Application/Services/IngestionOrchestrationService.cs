using StockMarketData.Application.Models;
using StockMarketData.Application.Utilities;

namespace StockMarketData.Application.Services;

public sealed class IngestionOrchestrationService(
    IIngestionService ingestionService,
    ISymbolQueueSeeder symbolQueueSeeder,
    IHistoryQueueProcessor historyQueueProcessor,
    IHistoryParser historyParser,
    IMarketDaySyncService marketDaySyncService)
    : IIngestionOrchestrationService
{
    public async Task<OrchestrationResult> ImportSymbolsAndSeedQueueAsync(
        CancellationToken cancellationToken)
    {
        var symbolsResult = await ingestionService.ImportSymbolsDailyAsync(cancellationToken);
        if (!symbolsResult.Succeeded)
        {
            return new OrchestrationResult(
                false,
                $"دریافت نمادها ناموفق بود: {symbolsResult.Message}",
                SymbolsResult: symbolsResult);
        }

        var seedResult = await symbolQueueSeeder.SeedFromLatestSnapshotAsync(cancellationToken);
        return new OrchestrationResult(
            seedResult.Succeeded,
            seedResult.Message,
            SymbolsResult: symbolsResult,
            QueueSeedResult: seedResult);
    }

    public async Task<OrchestrationResult> ImportIndicatorsAsync(
        CancellationToken cancellationToken)
    {
        var result = await ingestionService.ImportIndicatorsDailyAsync(cancellationToken);
        return new OrchestrationResult(
            result.Succeeded,
            result.Message,
            IndicatorsResult: result);
    }

    public async Task<OrchestrationResult> SeedQueueAsync(
        CancellationToken cancellationToken)
    {
        var result = await symbolQueueSeeder.SeedFromLatestSnapshotAsync(cancellationToken);
        return new OrchestrationResult(
            result.Succeeded,
            result.Message,
            QueueSeedResult: result);
    }

    public async Task<OrchestrationResult> ProcessHistoryQueueAsync(
        CancellationToken cancellationToken)
    {
        var queueResult = await historyQueueProcessor.ProcessAsync(cancellationToken);
        var parseResult = await historyParser.ParsePendingAsync(cancellationToken);
        var succeeded =
            (queueResult.Succeeded || queueResult.QuotaExceeded) &&
            parseResult.Succeeded;

        return new OrchestrationResult(
            succeeded,
            $"{queueResult.Message} {parseResult.Message}",
            QueueProcessingResult: queueResult,
            HistoryParseResult: parseResult);
    }

    public async Task<OrchestrationResult> ParsePendingHistoryAsync(
        CancellationToken cancellationToken)
    {
        var result = await historyParser.ParsePendingAsync(cancellationToken);
        return new OrchestrationResult(
            result.Succeeded,
            result.Message,
            HistoryParseResult: result);
    }

    public async Task<OrchestrationResult> SyncMarketRangeAsync(
        string fromDateFa,
        string toDateFa,
        CancellationToken cancellationToken)
    {
        if (!PersianDateParser.TryParse(fromDateFa, out var fromDate))
        {
            return new OrchestrationResult(false, $"تاریخ شروع «{fromDateFa}» معتبر نیست.");
        }

        if (!PersianDateParser.TryParse(toDateFa, out var toDate))
        {
            return new OrchestrationResult(false, $"تاریخ پایان «{toDateFa}» معتبر نیست.");
        }

        var result = await marketDaySyncService.SyncRangeAsync(
            fromDate,
            toDate,
            cancellationToken);

        return new OrchestrationResult(
            result.Succeeded,
            result.Message,
            MarketDaySyncResult: result);
    }

    public async Task<OrchestrationResult> SyncMarketThroughTodayAsync(
        CancellationToken cancellationToken)
    {
        var result = await marketDaySyncService.SyncThroughTodayAsync(cancellationToken);
        return new OrchestrationResult(
            result.Succeeded,
            result.Message,
            MarketDaySyncResult: result);
    }

    public async Task<OrchestrationResult> RunDailyPipelineAsync(
        CancellationToken cancellationToken)
    {
        var result = await marketDaySyncService.SyncThroughTodayAsync(cancellationToken);

        // پایان سهمیه به‌تنهایی خطا نیست؛ MarketDaySyncResult فقط در صورت خطای واقعی Succeeded=false می‌شود.
        return new OrchestrationResult(
            result.Succeeded,
            $"Pipeline روزانه پایان یافت. {result.Message}",
            MarketDaySyncResult: result);
    }
}
