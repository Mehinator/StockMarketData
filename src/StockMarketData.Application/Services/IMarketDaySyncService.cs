using StockMarketData.Application.Models;

namespace StockMarketData.Application.Services;

public interface IMarketDaySyncService
{
    Task<MarketDaySyncResult> SyncRangeAsync(
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken);

    Task<MarketDaySyncResult> SyncThroughTodayAsync(CancellationToken cancellationToken);
}
