using StockMarketData.Application.Models;

namespace StockMarketData.Application.Services;

public interface IMarketDayParser
{
    Task<MarketDayParseResult> ParseAsync(
        long apiResponseId,
        DateOnly marketDate,
        string marketDateFa,
        CancellationToken cancellationToken);
}
