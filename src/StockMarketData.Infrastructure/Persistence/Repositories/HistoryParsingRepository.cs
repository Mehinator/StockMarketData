using System.Data;
using Microsoft.EntityFrameworkCore;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models;
using StockMarketData.Domain.Entities.Ingestion;
using StockMarketData.Domain.Enums;

namespace StockMarketData.Infrastructure.Persistence.Repositories;

public sealed class HistoryParsingRepository(StockMarketDbContext dbContext)
    : IHistoryParsingRepository
{
    public async Task<IReadOnlyList<ApiResponse>> GetPendingResponsesAsync(
        int maximumCount,
        CancellationToken cancellationToken)
    {
        return await dbContext.ApiResponses
            .AsNoTracking()
            .Where(x =>
                x.ApiType == ApiType.SymbolHistory &&
                x.HttpStatusCode >= 200 &&
                x.HttpStatusCode < 300 &&
                x.ResponseBody != null &&
                !x.IsParsed)
            .OrderBy(x => x.ApiResponseId)
            .Take(maximumCount)
            .ToListAsync(cancellationToken);
    }

    public Task<long?> GetExpectedInstrumentCodeAsync(
        string symbolName,
        CancellationToken cancellationToken)
    {
        return dbContext.SymbolHistoryQueues
            .AsNoTracking()
            .Where(x => x.SymbolName == symbolName)
            .Select(x => x.InstanceCode)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<HistorySaveResult> SaveParsedAsync(
        ApiResponse sourceResponse,
        IReadOnlyList<SymbolHistory> rows,
        CancellationToken cancellationToken)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            dbContext.ChangeTracker.Clear();

            await using var transaction = await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            var response = await dbContext.ApiResponses.SingleAsync(
                x => x.ApiResponseId == sourceResponse.ApiResponseId,
                cancellationToken);

            if (response.IsParsed)
            {
                await transaction.CommitAsync(cancellationToken);
                return new HistorySaveResult(0, 0);
            }

            var instrumentCodes = rows
                .Select(x => x.InstrumentCode!)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            var tradeDatesFa = rows
                .Select(x => x.TradeDateFa!)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            var existingRows = await dbContext.SymbolHistories
                .Where(x =>
                    x.InstrumentCode != null &&
                    x.TradeDateFa != null &&
                    instrumentCodes.Contains(x.InstrumentCode) &&
                    tradeDatesFa.Contains(x.TradeDateFa))
                .ToListAsync(cancellationToken);

            var existingByKey = existingRows.ToDictionary(
                x => BuildKey(x.InstrumentCode!, x.TradeDateFa!),
                StringComparer.Ordinal);

            var inserted = 0;
            var updated = 0;

            foreach (var row in rows)
            {
                var key = BuildKey(row.InstrumentCode!, row.TradeDateFa!);
                if (existingByKey.TryGetValue(key, out var existing))
                {
                    existing.SyncRunId = row.SyncRunId;
                    existing.ApiResponseId = row.ApiResponseId;
                    existing.SourceRowNumber = row.SourceRowNumber;
                    existing.SymbolName = row.SymbolName;
                    existing.TradeDate = row.TradeDate;
                    existing.RecordJson = row.RecordJson;
                    existing.ReceivedAtUtc = row.ReceivedAtUtc;
                    updated++;
                    continue;
                }

                dbContext.SymbolHistories.Add(row);
                existingByKey.Add(key, row);
                inserted++;
            }

            response.IsParsed = true;
            response.ParseError = null;

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new HistorySaveResult(inserted, updated);
        });
    }

    public async Task MarkParseFailedAsync(
        long apiResponseId,
        string errorMessage,
        CancellationToken cancellationToken)
    {
        dbContext.ChangeTracker.Clear();

        var response = await dbContext.ApiResponses.SingleAsync(
            x => x.ApiResponseId == apiResponseId,
            cancellationToken);

        response.IsParsed = false;
        response.ParseError = Truncate(errorMessage, 4000);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<int> GetPendingCountAsync(CancellationToken cancellationToken) =>
        dbContext.ApiResponses.CountAsync(
            x =>
                x.ApiType == ApiType.SymbolHistory &&
                x.HttpStatusCode >= 200 &&
                x.HttpStatusCode < 300 &&
                x.ResponseBody != null &&
                !x.IsParsed,
            cancellationToken);

    private static string BuildKey(string instrumentCode, string tradeDateFa) =>
        $"{instrumentCode}|{tradeDateFa}";

    private static string Truncate(string value, int maximumLength) =>
        value.Length <= maximumLength ? value : value[..maximumLength];
}
