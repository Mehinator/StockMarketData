namespace StockMarketData.Application.Models.Patterns;

public sealed record PatternScanResult(
    DateOnly? LatestMarketDate,
    string? LatestMarketDateFa,
    int LoadedTradingDays,
    int ScannedSymbolCount,
    int InsufficientHistoryCount,
    IReadOnlyList<PatternSymbolResult> Matches,
    string? Warning);
