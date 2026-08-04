using StockMarketData.Application.Models;
using StockMarketData.Domain.Enums;

namespace StockMarketData.Application.Services;

public interface IAdminDashboardService
{
    Task<AdminDashboardSnapshot> GetDashboardAsync(CancellationToken cancellationToken);

    Task<PagedResult<QueueItemSummary>> GetQueuePageAsync(
        int pageNumber,
        int pageSize,
        SymbolHistoryQueueStatus? status,
        string? search,
        CancellationToken cancellationToken);
}
