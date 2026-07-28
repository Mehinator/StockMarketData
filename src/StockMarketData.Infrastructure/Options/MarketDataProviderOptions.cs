namespace StockMarketData.Infrastructure.Options;

public sealed class MarketDataProviderOptions
{
    public const string SectionName = "MarketDataProvider";

    public string BaseUrl { get; set; } = "https://apis.sourcearena.ir/api/";
    public string Token { get; set; } = string.Empty;
    public int RequestTimeoutSeconds { get; set; } = 60;
}
