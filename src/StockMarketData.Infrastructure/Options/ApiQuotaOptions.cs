namespace StockMarketData.Infrastructure.Options;

public sealed class ApiQuotaOptions
{
    public const string SectionName = "ApiQuota";

    public int MaximumRequestCount { get; set; } = 500;
    public int InternalRequestLimit { get; set; } = 480;
}
