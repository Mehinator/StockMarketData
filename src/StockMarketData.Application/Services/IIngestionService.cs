using StockMarketData.Application.Models;

namespace StockMarketData.Application.Services;

public interface IIngestionService
{
    Task<IngestionResult> ImportSymbolsDailyAsync(CancellationToken cancellationToken);
    Task<IngestionResult> ImportSymbolHistoryRawAsync(string symbolName, int days, CancellationToken cancellationToken);
    Task<IngestionResult> ImportIndicatorsDailyAsync(CancellationToken cancellationToken);
    Task<IngestionResult> ImportMarketDayRawAsync(DateOnly marketDate, string marketDateFa, CancellationToken cancellationToken);
}
