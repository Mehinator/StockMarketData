using StockMarketData.Application.Models;

namespace StockMarketData.Application.Services;

public interface IIngestionOrchestrationService
{
    Task<OrchestrationResult> ImportSymbolsAndSeedQueueAsync(CancellationToken cancellationToken);
    Task<OrchestrationResult> ImportIndicatorsAsync(CancellationToken cancellationToken);
    Task<OrchestrationResult> SeedQueueAsync(CancellationToken cancellationToken);
    Task<OrchestrationResult> ProcessHistoryQueueAsync(CancellationToken cancellationToken);
    Task<OrchestrationResult> ParsePendingHistoryAsync(CancellationToken cancellationToken);
    Task<OrchestrationResult> SyncMarketRangeAsync(string fromDateFa, string toDateFa, CancellationToken cancellationToken);
    Task<OrchestrationResult> SyncMarketThroughTodayAsync(CancellationToken cancellationToken);
    Task<OrchestrationResult> RunDailyPipelineAsync(CancellationToken cancellationToken);
}
