namespace StockMarketData.Application.Models;

public sealed record MarketDayQueueClaim(
    long MarketDayQueueId,
    DateOnly MarketDate,
    string MarketDateFa,
    short AttemptCount);
