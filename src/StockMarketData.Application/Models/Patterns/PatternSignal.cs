namespace StockMarketData.Application.Models.Patterns;

public sealed record PatternSignal(
    string Code,
    string Title,
    string Group,
    DateOnly OccurredAt,
    string OccurredAtFa,
    int BarsAgo,
    string Description,
    bool IsStateSignal = false);
