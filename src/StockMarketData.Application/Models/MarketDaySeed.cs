namespace StockMarketData.Application.Models;

public sealed record MarketDaySeed(
    DateOnly MarketDate,
    string MarketDateFa,
    bool IsClosed);
