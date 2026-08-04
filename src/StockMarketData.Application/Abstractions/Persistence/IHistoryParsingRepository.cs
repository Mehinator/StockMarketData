using StockMarketData.Application.Models;
using StockMarketData.Domain.Entities.Ingestion;

namespace StockMarketData.Application.Abstractions.Persistence;

public interface IHistoryParsingRepository
{
    Task<IReadOnlyList<ApiResponse>> GetPendingResponsesAsync(
        int maximumCount,
        CancellationToken cancellationToken);

    Task<long?> GetExpectedInstrumentCodeAsync(
        string symbolName,
        CancellationToken cancellationToken);

    Task<HistorySaveResult> SaveParsedAsync(
        ApiResponse sourceResponse,
        IReadOnlyList<SymbolHistory> rows,
        CancellationToken cancellationToken);

    Task MarkParseFailedAsync(
        long apiResponseId,
        string errorMessage,
        CancellationToken cancellationToken);

    Task<int> GetPendingCountAsync(CancellationToken cancellationToken);
}
