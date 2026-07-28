namespace StockMarketData.Application.Abstractions.Persistence;

public interface IDailyJsonSnapshotRepository
{
    Task<long> UpsertSymbolSnapshotAsync(
        DateOnly snapshotDate,
        string snapshotDateFa,
        string responseJson,
        CancellationToken cancellationToken);

    Task<long> UpsertIndicatorSnapshotAsync(
        DateOnly indicatorDate,
        string indicatorDateFa,
        string responseJson,
        CancellationToken cancellationToken);
}
