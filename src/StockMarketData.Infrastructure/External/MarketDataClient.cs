using Microsoft.Extensions.Options;
using StockMarketData.Application.Abstractions.External;
using StockMarketData.Application.Models;
using StockMarketData.Infrastructure.Options;

namespace StockMarketData.Infrastructure.External;

public sealed class MarketDataClient(
    HttpClient httpClient,
    IOptions<MarketDataProviderOptions> options) : IMarketDataClient
{
    private readonly MarketDataProviderOptions _options = options.Value;

    public Task<ApiCallResult> GetSymbolsAsync(CancellationToken cancellationToken) =>
        SendAsync(
            new Dictionary<string, string?>
            {
                ["all"] = null,
                ["type"] = "0"
            },
            cancellationToken);

    public Task<ApiCallResult> GetSymbolHistoryAsync(
        string symbolName,
        int days,
        CancellationToken cancellationToken) =>
        SendAsync(
            new Dictionary<string, string?>
            {
                ["name"] = symbolName,
                ["days"] = days.ToString(System.Globalization.CultureInfo.InvariantCulture)
            },
            cancellationToken);

    public Task<ApiCallResult> GetIndicatorsAsync(CancellationToken cancellationToken) =>
        SendAsync(
            new Dictionary<string, string?>
            {
                ["all_indicators"] = "all"
            },
            cancellationToken);

    public Task<ApiCallResult> GetMarketDayAsync(
        string marketDateFa,
        CancellationToken cancellationToken) =>
        SendAsync(
            new Dictionary<string, string?>
            {
                ["all"] = null,
                ["type"] = "0",
                ["time"] = marketDateFa
            },
            cancellationToken);

    private async Task<ApiCallResult> SendAsync(
        IReadOnlyDictionary<string, string?> parameters,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.Token))
        {
            throw new InvalidOperationException(
                "توکن وب‌سرویس تنظیم نشده است. مقدار MarketDataProvider:Token را با User Secrets یا Environment Variable تنظیم کنید.");
        }

        var requestedAtUtc = DateTimeOffset.UtcNow;
        using var request = new HttpRequestMessage(HttpMethod.Get, BuildRelativeUri(parameters));
        using var response = await httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        return new ApiCallResult(
            (int)response.StatusCode,
            responseBody,
            requestedAtUtc,
            DateTimeOffset.UtcNow);
    }

    private string BuildRelativeUri(IReadOnlyDictionary<string, string?> parameters)
    {
        var queryParts = new List<string>
        {
            $"token={Uri.EscapeDataString(_options.Token)}"
        };

        foreach (var parameter in parameters)
        {
            queryParts.Add(parameter.Value is null
                ? Uri.EscapeDataString(parameter.Key)
                : $"{Uri.EscapeDataString(parameter.Key)}={Uri.EscapeDataString(parameter.Value)}");
        }

        return $"?{string.Join('&', queryParts)}";
    }
}
