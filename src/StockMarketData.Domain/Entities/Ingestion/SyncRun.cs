using StockMarketData.Domain.Enums;

namespace StockMarketData.Domain.Entities.Ingestion;

public sealed class SyncRun
{
    public long SyncRunId { get; set; }
    public SyncType SyncType { get; set; }
    public SyncRunStatus Status { get; set; }
    public DateTimeOffset StartedAtUtc { get; set; }
    public DateTimeOffset? FinishedAtUtc { get; set; }
    public int RequestCount { get; set; }
    public int ReceivedRowCount { get; set; }
    public int InsertedRowCount { get; set; }
    public int UpdatedRowCount { get; set; }
    public int SkippedRowCount { get; set; }
    public int FailedRowCount { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}
