using StockMarketData.Domain.Enums;

namespace StockMarketData.Domain.Entities.Ingestion;

public sealed class MarketDayQueue
{
    public long MarketDayQueueId { get; set; }
    public DateOnly MarketDate { get; set; }
    public string MarketDateFa { get; set; } = string.Empty;
    public MarketDayQueueStatus QueueStatus { get; set; }
    public short AttemptCount { get; set; }
    public DateTimeOffset? LastAttemptAtUtc { get; set; }
    public DateTimeOffset? NextAttemptAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public int? LastHttpStatusCode { get; set; }
    public long? LastApiResponseId { get; set; }
    public int ReceivedRowCount { get; set; }
    public int InsertedRowCount { get; set; }
    public int UpdatedRowCount { get; set; }
    public int SkippedRowCount { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public ApiResponse? LastApiResponse { get; set; }
}
