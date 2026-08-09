using StockMarketData.Application.Models;

namespace StockMarketData.Application.Abstractions.External;

public interface IMarketDataClient
{
    Task<ApiCallResult> GetSymbolsAsync(CancellationToken cancellationToken);
    Task<ApiCallResult> GetSymbolHistoryAsync(string symbolName, int days, CancellationToken cancellationToken);
    Task<ApiCallResult> GetIndicatorsAsync(CancellationToken cancellationToken);
    Task<ApiCallResult> GetMarketDayAsync(string marketDateFa, CancellationToken cancellationToken);
}
