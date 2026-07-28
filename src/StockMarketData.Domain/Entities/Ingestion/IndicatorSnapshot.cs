namespace StockMarketData.Domain.Entities.Ingestion;

public sealed class IndicatorSnapshot
{
    public long IndicatorSnapshotId { get; set; }
    public DateOnly IndicatorDate { get; set; }
    public string IndicatorDateFa { get; set; } = string.Empty;
    public string ResponseJson { get; set; } = "{}";
}
