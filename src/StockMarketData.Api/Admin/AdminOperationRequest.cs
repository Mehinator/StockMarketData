namespace StockMarketData.Api.Admin;

public sealed record AdminOperationRequest(
    AdminOperationType OperationType,
    string? FromDateFa = null,
    string? ToDateFa = null);
