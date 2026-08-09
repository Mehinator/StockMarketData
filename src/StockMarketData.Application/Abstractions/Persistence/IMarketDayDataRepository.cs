using StockMarketData.Application.Models;
using StockMarketData.Domain.Entities.Ingestion;
using StockMarketData.Domain.Entities.Market;

namespace StockMarketData.Application.Abstractions.Persistence;

public interface IMarketDayDataRepository
{
    Task<ApiResponse?> GetResponseAsync(long apiResponseId, CancellationToken cancellationToken);

    Task<MarketDaySaveResult> SaveParsedAsync(
        ApiResponse sourceResponse,
        IReadOnlyList<DailySymbolMarketData> rows,
        CancellationToken cancellationToken);

    Task MarkParseFailedAsync(
        long apiResponseId,
        string errorMessage,
        CancellationToken cancellationToken);
}
