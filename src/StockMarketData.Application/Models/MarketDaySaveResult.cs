namespace StockMarketData.Application.Models;

public sealed record MarketDaySaveResult(
    int InsertedRowCount,
    int UpdatedRowCount);
