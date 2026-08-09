namespace StockMarketData.Application.Models;

public sealed record MarketDayParseResult(
    bool Succeeded,
    int ReceivedRowCount,
    int InsertedRowCount,
    int UpdatedRowCount,
    int SkippedRowCount,
    string Message);
