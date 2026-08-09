using StockMarketData.Application.Models.Patterns;

namespace StockMarketData.Application.Abstractions.Persistence;

public interface IPatternDataRepository
{
    Task<IReadOnlyList<PatternMarketBar>> GetRecentBarsAsync(
        int tradingDayCount,
        CancellationToken cancellationToken);
}
