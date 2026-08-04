using StockMarketData.Application.Models;
using StockMarketData.Application.Utilities;

namespace StockMarketData.Application.Services;

public sealed class IngestionOrchestrationService(
    IIngestionService ingestionService,
    ISymbolQueueSeeder symbolQueueSeeder,
    IHistoryQueueProcessor historyQueueProcessor,
    IHistoryParser historyParser,
    StockMarketData.Application.Abstractions.Persistence.ISymbolSnapshotReader snapshotReader)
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

    public async Task<OrchestrationResult> RunDailyPipelineAsync(
        CancellationToken cancellationToken)
    {
        var iranNow = IranClock.GetIranNow();
        var today = DateOnly.FromDateTime(iranNow.DateTime);

        IngestionResult? symbolsResult = null;
        QueueSeedResult queueSeedResult;

        if (await snapshotReader.HasSymbolSnapshotAsync(today, cancellationToken))
        {
            queueSeedResult = await symbolQueueSeeder.SeedFromLatestSnapshotAsync(cancellationToken);
            if (!queueSeedResult.Succeeded)
            {
                return new OrchestrationResult(
                    false,
                    $"Pipeline متوقف شد. {queueSeedResult.Message}",
                    QueueSeedResult: queueSeedResult);
            }
        }
        else
        {
            var symbolsAndQueue = await ImportSymbolsAndSeedQueueAsync(cancellationToken);
            if (!symbolsAndQueue.Succeeded)
            {
                return symbolsAndQueue with
                {
                    Message = $"Pipeline متوقف شد. {symbolsAndQueue.Message}"
                };
            }

            symbolsResult = symbolsAndQueue.SymbolsResult;
            queueSeedResult = symbolsAndQueue.QueueSeedResult!;
        }

        IngestionResult? indicatorsResult = null;
        var indicatorsMessage = "اندیکاتورها به دلیل نرسیدن ساعت ایران به 15 اجرا نشدند.";

        if (iranNow.Hour >= 15)
        {
            if (await snapshotReader.HasIndicatorSnapshotAsync(today, cancellationToken))
            {
                indicatorsMessage = "اندیکاتورهای امروز از قبل ذخیره شده بودند و درخواست جدید ارسال نشد.";
            }
            else
            {
                indicatorsResult = await ingestionService.ImportIndicatorsDailyAsync(cancellationToken);
                indicatorsMessage = indicatorsResult.Message;
            }
        }

        var queueResult = await historyQueueProcessor.ProcessAsync(cancellationToken);
        var parseResult = await historyParser.ParsePendingAsync(cancellationToken);

        var succeeded =
            (indicatorsResult?.Succeeded ?? true) &&
            (queueResult.Succeeded || queueResult.QuotaExceeded) &&
            parseResult.Succeeded;

        return new OrchestrationResult(
            succeeded,
            $"Pipeline پایان یافت. {indicatorsMessage} {queueResult.Message} {parseResult.Message}",
            SymbolsResult: symbolsResult,
            QueueSeedResult: queueSeedResult,
            IndicatorsResult: indicatorsResult,
            QueueProcessingResult: queueResult,
            HistoryParseResult: parseResult);
    }
}
