using StockMarketData.Application.Models;

namespace StockMarketData.Application.Abstractions.Persistence;

public interface IAdminDashboardRepository
{
    Task<ApiQuotaStatus> GetQuotaStatusAsync(
        DateOnly usageDate,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<SyncRunSummary>> GetLatestRunsAsync(
        int count,
        CancellationToken cancellationToken);

    Task<MarketDataOverview> GetMarketDataOverviewAsync(
        CancellationToken cancellationToken);
}
