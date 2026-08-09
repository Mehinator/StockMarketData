namespace StockMarketData.Application.Models.Patterns;

public sealed record PatternSymbolResult(
    long InstrumentCode,
    string SymbolName,
    DateOnly LatestMarketDate,
    string LatestMarketDateFa,
    int ValidBarCount,
    long LatestClosePrice,
    IReadOnlyList<PatternSignal> Signals)
{
    public int ConfirmationCount => Signals.Count;
}
