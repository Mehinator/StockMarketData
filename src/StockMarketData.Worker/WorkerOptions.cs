namespace StockMarketData.Worker;

public sealed class WorkerOptions
{
    public const string SectionName = "Worker";

    public bool Enabled { get; set; }
    public string Operation { get; set; } = "Symbols";
    public int HistoryDays { get; set; } = 250;
    public string[] Symbols { get; set; } = [];
}
