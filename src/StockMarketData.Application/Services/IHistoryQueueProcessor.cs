using StockMarketData.Application.Models;

namespace StockMarketData.Application.Services;

public interface IHistoryQueueProcessor
{
    Task<QueueProcessingResult> ProcessAsync(CancellationToken cancellationToken);
    Task<int> RetryFailedAsync(CancellationToken cancellationToken);
}
