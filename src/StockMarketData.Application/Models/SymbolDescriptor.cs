namespace StockMarketData.Application.Models;

public sealed record SymbolDescriptor(
    long? InstanceCode,
    string SymbolName,
    string? FullName);
