namespace StockMarketData.Application.Abstractions.Persistence;

public interface ISymbolSnapshotReader
{
    Task<string?> GetLatestResponseJsonAsync(CancellationToken cancellationToken);
    Task<bool> HasSymbolSnapshotAsync(DateOnly snapshotDate, CancellationToken cancellationToken);
    Task<bool> HasIndicatorSnapshotAsync(DateOnly indicatorDate, CancellationToken cancellationToken);
}
