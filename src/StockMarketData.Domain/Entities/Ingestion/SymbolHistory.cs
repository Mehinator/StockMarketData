namespace StockMarketData.Domain.Entities.Ingestion;

public sealed class SymbolHistory
{
    public long SymbolHistoryId { get; set; }
    public long SyncRunId { get; set; }
    public long ApiResponseId { get; set; }
    public int SourceRowNumber { get; set; }
    public string? InstrumentCode { get; set; }
    public string SymbolName { get; set; } = string.Empty;
    public DateOnly? TradeDate { get; set; }
    public string? TradeDateFa { get; set; }
    public string RecordJson { get; set; } = "{}";
    public DateTimeOffset ReceivedAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }

    public SyncRun SyncRun { get; set; } = null!;
    public ApiResponse ApiResponse { get; set; } = null!;
}
