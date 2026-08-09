using System.Data;
using Microsoft.EntityFrameworkCore;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models;
using StockMarketData.Domain.Entities.Ingestion;
using StockMarketData.Domain.Entities.Market;

namespace StockMarketData.Infrastructure.Persistence.Repositories;

public sealed class MarketDayDataRepository(StockMarketDbContext dbContext)
    : IMarketDayDataRepository
{
    public Task<ApiResponse?> GetResponseAsync(
        long apiResponseId,
        CancellationToken cancellationToken) =>
        dbContext.ApiResponses
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.ApiResponseId == apiResponseId, cancellationToken);

    public async Task<MarketDaySaveResult> SaveParsedAsync(
        ApiResponse sourceResponse,
        IReadOnlyList<DailySymbolMarketData> rows,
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
                return new MarketDaySaveResult(0, 0);
            }

            var marketDate = rows[0].MarketDate;
            var instrumentCodes = rows
                .Select(x => x.InstrumentCode)
                .Distinct()
                .ToArray();

            var existingRows = await dbContext.DailySymbolMarketData
                .Where(x =>
                    x.MarketDate == marketDate &&
                    instrumentCodes.Contains(x.InstrumentCode))
                .ToListAsync(cancellationToken);

            var existingByInstrument = existingRows.ToDictionary(x => x.InstrumentCode);
            var inserted = 0;
            var updated = 0;

            foreach (var row in rows)
            {
                if (existingByInstrument.TryGetValue(row.InstrumentCode, out var existing))
                {
                    Copy(existing, row);
                    updated++;
                    continue;
                }

                dbContext.DailySymbolMarketData.Add(row);
                existingByInstrument.Add(row.InstrumentCode, row);
                inserted++;
            }

            response.IsParsed = true;
            response.ParseError = null;

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new MarketDaySaveResult(inserted, updated);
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

    private static void Copy(DailySymbolMarketData target, DailySymbolMarketData source)
    {
        target.MarketDateFa = source.MarketDateFa;
        target.ApiResponseId = source.ApiResponseId;
        target.SourceRowNumber = source.SourceRowNumber;
        target.SymbolName = source.SymbolName;
        target.NamadCode = source.NamadCode;
        target.CompanyCode = source.CompanyCode;
        target.IndustryCode = source.IndustryCode;
        target.SubIndustryCode = source.SubIndustryCode;
        target.FullName = source.FullName;
        target.LatinName = source.LatinName;
        target.TypeName = source.TypeName;
        target.SubTypeName = source.SubTypeName;
        target.MarketName = source.MarketName;
        target.StateName = source.StateName;
        target.LastUpdateTime = source.LastUpdateTime;
        target.SourceLastTradeDate = source.SourceLastTradeDate;
        target.YesterdayPrice = source.YesterdayPrice;
        target.FirstPrice = source.FirstPrice;
        target.LowPrice = source.LowPrice;
        target.HighPrice = source.HighPrice;
        target.ClosePrice = source.ClosePrice;
        target.ClosePriceChange = source.ClosePriceChange;
        target.ClosePriceChangePercent = source.ClosePriceChangePercent;
        target.FinalPrice = source.FinalPrice;
        target.FinalPriceChange = source.FinalPriceChange;
        target.FinalPriceChangePercent = source.FinalPriceChangePercent;
        target.Eps = source.Eps;
        target.PeRatio = source.PeRatio;
        target.FreeFloatPercent = source.FreeFloatPercent;
        target.BasisVolume = source.BasisVolume;
        target.AllStocks = source.AllStocks;
        target.TradeVolume = source.TradeVolume;
        target.TradeValue = source.TradeValue;
        target.TradeNumber = source.TradeNumber;
        target.MarketValue = source.MarketValue;
        target.RealBuyCount = source.RealBuyCount;
        target.CorporateBuyCount = source.CorporateBuyCount;
        target.RealSellCount = source.RealSellCount;
        target.CorporateSellCount = source.CorporateSellCount;
        target.RealBuyVolume = source.RealBuyVolume;
        target.CorporateBuyVolume = source.CorporateBuyVolume;
        target.RealSellVolume = source.RealSellVolume;
        target.CorporateSellVolume = source.CorporateSellVolume;
        target.RealBuyValue = source.RealBuyValue;
        target.CorporateBuyValue = source.CorporateBuyValue;
        target.RealSellValue = source.RealSellValue;
        target.CorporateSellValue = source.CorporateSellValue;
        target.RecordJson = source.RecordJson;
        target.ReceivedAtUtc = source.ReceivedAtUtc;
    }

    private static string Truncate(string value, int maximumLength) =>
        value.Length <= maximumLength ? value : value[..maximumLength];
}
