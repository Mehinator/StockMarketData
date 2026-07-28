using StockMarketData.Domain.Enums;

namespace StockMarketData.Domain.Entities.Ingestion;

public sealed class ApiResponse
{
    public long ApiResponseId { get; set; }
    public long SyncRunId { get; set; }
    public ApiType ApiType { get; set; }
    public string? RequestKey { get; set; }
    public string? RequestParameters { get; set; }
    public DateTimeOffset RequestedAtUtc { get; set; }
    public DateTimeOffset ResponseReceivedAtUtc { get; set; }
    public int? HttpStatusCode { get; set; }
    public string? ResponseHash { get; set; }
    public string? ResponseBody { get; set; }
    public bool IsParsed { get; set; }
    public string? ParseError { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }

    public SyncRun SyncRun { get; set; } = null!;
}
