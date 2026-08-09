using StockMarketData.Domain.Entities.Ingestion;

namespace StockMarketData.Domain.Entities.Market;

public sealed class DailySymbolMarketData
{
    public long DailySymbolMarketDataId { get; set; }
    public DateOnly MarketDate { get; set; }
    public string MarketDateFa { get; set; } = string.Empty;
    public long ApiResponseId { get; set; }
    public int SourceRowNumber { get; set; }

    public long InstrumentCode { get; set; }
    public string SymbolName { get; set; } = string.Empty;
    public string? NamadCode { get; set; }
    public string? CompanyCode { get; set; }
    public string? IndustryCode { get; set; }
    public string? SubIndustryCode { get; set; }
    public string? FullName { get; set; }
    public string? LatinName { get; set; }
    public string? TypeName { get; set; }
    public string? SubTypeName { get; set; }
    public string? MarketName { get; set; }
    public string? StateName { get; set; }
    public int? LastUpdateTime { get; set; }
    public int? SourceLastTradeDate { get; set; }

    public long? YesterdayPrice { get; set; }
    public long? FirstPrice { get; set; }
    public long? LowPrice { get; set; }
    public long? HighPrice { get; set; }
    public long? ClosePrice { get; set; }
    public long? ClosePriceChange { get; set; }
    public decimal? ClosePriceChangePercent { get; set; }
    public long? FinalPrice { get; set; }
    public long? FinalPriceChange { get; set; }
    public decimal? FinalPriceChangePercent { get; set; }

    public long? Eps { get; set; }
    public decimal? PeRatio { get; set; }
    public decimal? FreeFloatPercent { get; set; }
    public long? BasisVolume { get; set; }
    public long? AllStocks { get; set; }

    public long? TradeVolume { get; set; }
    public long? TradeValue { get; set; }
    public long? TradeNumber { get; set; }
    public long? MarketValue { get; set; }

    public long? RealBuyCount { get; set; }
    public long? CorporateBuyCount { get; set; }
    public long? RealSellCount { get; set; }
    public long? CorporateSellCount { get; set; }
    public long? RealBuyVolume { get; set; }
    public long? CorporateBuyVolume { get; set; }
    public long? RealSellVolume { get; set; }
    public long? CorporateSellVolume { get; set; }
    public long? RealBuyValue { get; set; }
    public long? CorporateBuyValue { get; set; }
    public long? RealSellValue { get; set; }
    public long? CorporateSellValue { get; set; }

    public string RecordJson { get; set; } = "{}";
    public DateTimeOffset ReceivedAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }

    public ApiResponse ApiResponse { get; set; } = null!;
}
