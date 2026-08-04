using StockMarketData.Application.Services;

namespace StockMarketData.Api.Admin;

public sealed class AdminOperationBackgroundService(
    AdminOperationQueue queue,
    AdminOperationState state,
    IServiceScopeFactory serviceScopeFactory,
    ILogger<AdminOperationBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var operation in queue.ReadAllAsync(stoppingToken))
        {
            var title = GetTitle(operation);
            var operationToken = state.Start(title, stoppingToken);

            try
            {
                await using var scope = serviceScopeFactory.CreateAsyncScope();
                var orchestrator = scope.ServiceProvider
                    .GetRequiredService<IIngestionOrchestrationService>();

                if (operation == AdminOperationType.RetryFailed)
                {
                    var processor = scope.ServiceProvider
                        .GetRequiredService<IHistoryQueueProcessor>();
                    var affected = await processor.RetryFailedAsync(operationToken);
                    state.Complete(true, $"{affected} نماد برای تلاش مجدد به صف Pending برگشتند.");
                    continue;
                }

                var result = operation switch
                {
                    AdminOperationType.SymbolsAndSeed =>
                        await orchestrator.ImportSymbolsAndSeedQueueAsync(operationToken),
                    AdminOperationType.Indicators =>
                        await orchestrator.ImportIndicatorsAsync(operationToken),
                    AdminOperationType.SeedQueue =>
                        await orchestrator.SeedQueueAsync(operationToken),
                    AdminOperationType.ProcessHistoryQueue =>
                        await orchestrator.ProcessHistoryQueueAsync(operationToken),
                    AdminOperationType.ParseHistory =>
                        await orchestrator.ParsePendingHistoryAsync(operationToken),
                    AdminOperationType.DailyPipeline =>
                        await orchestrator.RunDailyPipelineAsync(operationToken),
                    _ => throw new InvalidOperationException("عملیات پنل پشتیبانی نمی‌شود.")
                };

                state.Complete(result.Succeeded, result.Message);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                state.Complete(false, "عملیات به دلیل توقف برنامه لغو شد.");
                return;
            }
            catch (OperationCanceledException) when (operationToken.IsCancellationRequested)
            {
                state.Complete(false, "عملیات با درخواست کاربر متوقف شد.");
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "عملیات پنل {Operation} با خطا متوقف شد.", operation);
                state.Complete(false, exception.Message);
            }
        }
    }

    private static string GetTitle(AdminOperationType operationType) => operationType switch
    {
        AdminOperationType.SymbolsAndSeed => "دریافت نمادها و ساخت صف",
        AdminOperationType.Indicators => "دریافت اندیکاتورها",
        AdminOperationType.SeedQueue => "بازسازی صف از Snapshot",
        AdminOperationType.ProcessHistoryQueue => "پردازش تاریخچه صف",
        AdminOperationType.ParseHistory => "Parse پاسخ‌های خام تاریخچه",
        AdminOperationType.DailyPipeline => "Pipeline روزانه",
        AdminOperationType.RetryFailed => "بازگرداندن خطاها به صف",
        _ => operationType.ToString()
    };
}
