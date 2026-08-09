namespace StockMarketData.Application.Models;

public sealed record MarketDaySyncResult(
    bool Succeeded,
    bool QuotaExceeded,
    int TrackedDayCount,
    int RequestedDayCount,
    int CompletedDayCount,
    int ClosedDayCount,
    int FailedDayCount,
    int ReceivedRowCount,
    int InsertedRowCount,
    int UpdatedRowCount,
    int SkippedRowCount,
    string Message);
