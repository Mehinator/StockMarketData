namespace StockMarketData.Application.Models;

public sealed record HistorySaveResult(
    int InsertedRowCount,
    int UpdatedRowCount);
