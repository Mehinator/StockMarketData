using StockMarketData.Domain.Enums;

namespace StockMarketData.Domain.Entities.Ingestion;

public sealed class SymbolHistoryQueue
{
    public long SymbolHistoryQueueId { get; set; }
    public string SymbolName { get; set; } = string.Empty;
    public SymbolHistoryQueueStatus QueueStatus { get; set; }
    public int Priority { get; set; }
    public short HistoryDays { get; set; } = 250;
    public short AttemptCount { get; set; }
    public DateTimeOffset? LastAttemptAtUtc { get; set; }
    public DateTimeOffset? NextAttemptAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public int? LastHttpStatusCode { get; set; }
    public long? LastApiResponseId { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public long? InstanceCode { get; set; }
    public string? FullName { get; set; }

    public ApiResponse? LastApiResponse { get; set; }
}
