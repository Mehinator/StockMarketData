namespace StockMarketData.Application.Options;

public sealed class HistoryParsingOptions
{
    public const string SectionName = "HistoryParsing";

    public int BatchSize { get; set; } = 1000;
}
