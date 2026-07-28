using System.Data;
using Microsoft.EntityFrameworkCore;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Domain.Entities.Ingestion;

namespace StockMarketData.Infrastructure.Persistence.Repositories;

public sealed class DailyJsonSnapshotRepository(
    StockMarketDbContext dbContext) : IDailyJsonSnapshotRepository
{
    public Task<long> UpsertSymbolSnapshotAsync(
        DateOnly snapshotDate,
        string snapshotDateFa,
        string responseJson,
        CancellationToken cancellationToken) =>
        ExecuteUpsertAsync(
            async token =>
            {
                var snapshot = await dbContext.SymbolSnapshots
                    .SingleOrDefaultAsync(
                        x => x.SnapshotDate == snapshotDate,
                        token);

                if (snapshot is null)
                {
                    snapshot = new SymbolSnapshot
                    {
                        SnapshotDate = snapshotDate,
                        SnapshotDateFa = snapshotDateFa,
                        ResponseJson = responseJson
                    };

                    dbContext.SymbolSnapshots.Add(snapshot);
                }
                else
                {
                    snapshot.SnapshotDateFa = snapshotDateFa;
                    snapshot.ResponseJson = responseJson;
                }

                await dbContext.SaveChangesAsync(token);
                return snapshot.SymbolSnapshotId;
            },
            cancellationToken);

    public Task<long> UpsertIndicatorSnapshotAsync(
        DateOnly indicatorDate,
        string indicatorDateFa,
        string responseJson,
        CancellationToken cancellationToken) =>
        ExecuteUpsertAsync(
            async token =>
            {
                var snapshot = await dbContext.IndicatorSnapshots
                    .SingleOrDefaultAsync(
                        x => x.IndicatorDate == indicatorDate,
                        token);

                if (snapshot is null)
                {
                    snapshot = new IndicatorSnapshot
                    {
                        IndicatorDate = indicatorDate,
                        IndicatorDateFa = indicatorDateFa,
                        ResponseJson = responseJson
                    };

                    dbContext.IndicatorSnapshots.Add(snapshot);
                }
                else
                {
                    snapshot.IndicatorDateFa = indicatorDateFa;
                    snapshot.ResponseJson = responseJson;
                }

                await dbContext.SaveChangesAsync(token);
                return snapshot.IndicatorSnapshotId;
            },
            cancellationToken);

    private async Task<long> ExecuteUpsertAsync(
        Func<CancellationToken, Task<long>> operation,
        CancellationToken cancellationToken)
    {
        var executionStrategy = dbContext.Database.CreateExecutionStrategy();

        return await executionStrategy.ExecuteAsync(async () =>
        {
            dbContext.ChangeTracker.Clear();

            await using var transaction = await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            var recordId = await operation(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return recordId;
        });
    }
}
