using Microsoft.EntityFrameworkCore;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models.Patterns;

namespace StockMarketData.Infrastructure.Persistence.Repositories;

public sealed class PatternDataRepository(StockMarketDbContext dbContext) : IPatternDataRepository
{
    public async Task<IReadOnlyList<PatternMarketBar>> GetRecentBarsAsync(
        int tradingDayCount,
        CancellationToken cancellationToken)
    {
        if (tradingDayCount <= 0)
        {
            return [];
        }

        var dates = await dbContext.DailySymbolMarketData
            .AsNoTracking()
            .Select(x => x.MarketDate)
            .Distinct()
            .OrderByDescending(x => x)
            .Take(tradingDayCount)
            .ToArrayAsync(cancellationToken);

        if (dates.Length == 0)
        {
            return [];
        }

        var firstDate = dates.Min();
        var lastDate = dates.Max();

        return await dbContext.DailySymbolMarketData
            .AsNoTracking()
            .Where(x =>
                x.MarketDate >= firstDate &&
                x.MarketDate <= lastDate &&
                x.FirstPrice.HasValue &&
                x.LowPrice.HasValue &&
                x.HighPrice.HasValue &&
                x.ClosePrice.HasValue &&
                x.FinalPrice.HasValue &&
                x.TradeVolume.HasValue)
            .OrderBy(x => x.InstrumentCode)
            .ThenBy(x => x.MarketDate)
            .Select(x => new PatternMarketBar(
                x.InstrumentCode,
                x.SymbolName,
                x.MarketDate,
                x.MarketDateFa,
                x.FirstPrice!.Value,
                x.LowPrice!.Value,
                x.HighPrice!.Value,
                x.ClosePrice!.Value,
                x.FinalPrice!.Value,
                x.TradeVolume!.Value,
                x.RealBuyCount,
                x.RealSellCount,
                x.RealBuyValue,
                x.RealSellValue))
            .ToArrayAsync(cancellationToken);
    }
}
