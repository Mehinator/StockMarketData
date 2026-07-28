namespace StockMarketData.Application.Models;

public sealed record ApiCallResult(
    int StatusCode,
    string ResponseBody,
    DateTimeOffset RequestedAtUtc,
    DateTimeOffset ResponseReceivedAtUtc)
{
    public bool IsSuccessStatusCode => StatusCode is >= 200 and <= 299;
}
