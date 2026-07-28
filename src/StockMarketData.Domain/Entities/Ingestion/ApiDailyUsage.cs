namespace StockMarketData.Domain.Entities.Ingestion;

public sealed class ApiDailyUsage
{
    public long ApiDailyUsageId { get; set; }
    public DateOnly UsageDate { get; set; }
    public int MaximumRequestCount { get; set; }
    public int InternalRequestLimit { get; set; }
    public int ReservedRequestCount { get; set; }
    public int UsedRequestCount { get; set; }
    public int FailedRequestCount { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
