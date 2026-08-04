namespace StockMarketData.Application.Models;

public sealed record HistoryParseResult(
    bool Succeeded,
    int ProcessedResponseCount,
    int ParsedResponseCount,
    int InsertedRowCount,
    int UpdatedRowCount,
    int FailedResponseCount,
    string Message);
