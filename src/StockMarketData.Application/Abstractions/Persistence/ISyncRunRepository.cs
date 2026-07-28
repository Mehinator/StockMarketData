using StockMarketData.Domain.Enums;

namespace StockMarketData.Application.Abstractions.Persistence;

public interface ISyncRunRepository
{
    Task<long> StartAsync(SyncType syncType, CancellationToken cancellationToken);
    Task CompleteAsync(long syncRunId, int requestCount, CancellationToken cancellationToken);
    Task FailAsync(long syncRunId, string errorMessage, int requestCount, CancellationToken cancellationToken);
}
