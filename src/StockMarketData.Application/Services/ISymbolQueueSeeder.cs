using StockMarketData.Application.Models;

namespace StockMarketData.Application.Services;

public interface ISymbolQueueSeeder
{
    Task<QueueSeedResult> SeedFromLatestSnapshotAsync(CancellationToken cancellationToken);
}
