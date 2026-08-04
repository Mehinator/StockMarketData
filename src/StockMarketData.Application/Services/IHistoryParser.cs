using StockMarketData.Application.Models;

namespace StockMarketData.Application.Services;

public interface IHistoryParser
{
    Task<HistoryParseResult> ParsePendingAsync(CancellationToken cancellationToken);
}
