using Microsoft.EntityFrameworkCore;
using StockMarketData.Application.Abstractions.Persistence;

namespace StockMarketData.Infrastructure.Persistence.Repositories;

public sealed class SymbolSnapshotReader(
    StockMarketDbContext dbContext) : ISymbolSnapshotReader
{
    public Task<string?> GetLatestResponseJsonAsync(
        CancellationToken cancellationToken) =>
        dbContext.SymbolSnapshots
            .AsNoTracking()
            .OrderByDescending(x => x.SnapshotDate)
            .ThenByDescending(x => x.SymbolSnapshotId)
            .Select(x => x.ResponseJson)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> HasSymbolSnapshotAsync(
        DateOnly snapshotDate,
        CancellationToken cancellationToken) =>
        dbContext.SymbolSnapshots
            .AsNoTracking()
            .AnyAsync(x => x.SnapshotDate == snapshotDate, cancellationToken);

    public Task<bool> HasIndicatorSnapshotAsync(
        DateOnly indicatorDate,
        CancellationToken cancellationToken) =>
        dbContext.IndicatorSnapshots
            .AsNoTracking()
            .AnyAsync(x => x.IndicatorDate == indicatorDate, cancellationToken);
}
