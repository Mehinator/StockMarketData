namespace StockMarketData.Domain.Entities.Ingestion;

public sealed class SymbolSnapshot
{
    public long SymbolSnapshotId { get; set; }
    public DateOnly SnapshotDate { get; set; }
    public string SnapshotDateFa { get; set; } = string.Empty;
    public string ResponseJson { get; set; } = "{}";
}
