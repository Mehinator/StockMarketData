namespace StockMarketData.Application.Models.Patterns;

public sealed record PatternMarketBar(
    long InstrumentCode,
    string SymbolName,
    DateOnly MarketDate,
    string MarketDateFa,
    long FirstPrice,
    long LowPrice,
    long HighPrice,
    long ClosePrice,
    long FinalPrice,
    long TradeVolume,
    long? RealBuyCount,
    long? RealSellCount,
    long? RealBuyValue,
    long? RealSellValue);
