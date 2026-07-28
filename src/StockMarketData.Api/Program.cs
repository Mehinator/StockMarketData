using Microsoft.Extensions.Options;
using StockMarketData.Api;
using StockMarketData.Application;
using StockMarketData.Application.Services;
using StockMarketData.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ManualIngestionOptions>(
    builder.Configuration.GetSection(ManualIngestionOptions.SectionName));

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.MapHealthChecks("/health");

app.MapGet("/api/system/readiness", () => Results.Ok(new
{
    Service = "StockMarketData.Api",
    Status = "Ready",
    UtcNow = DateTimeOffset.UtcNow
}));

var manualOptions = app.Services
    .GetRequiredService<IOptions<ManualIngestionOptions>>()
    .Value;

if (app.Environment.IsDevelopment() && manualOptions.Enabled)
{
    var group = app.MapGroup("/api/development/ingestion");

    group.MapPost("/symbols", async (
        IIngestionService service,
        CancellationToken cancellationToken) =>
        Results.Ok(await service.ImportSymbolsDailyAsync(cancellationToken)));

    group.MapPost("/indicators", async (
        IIngestionService service,
        CancellationToken cancellationToken) =>
        Results.Ok(await service.ImportIndicatorsDailyAsync(cancellationToken)));

    group.MapPost("/history", async (
        HistoryRequest request,
        IIngestionService service,
        CancellationToken cancellationToken) =>
        Results.Ok(await service.ImportSymbolHistoryRawAsync(
            request.SymbolName,
            request.Days,
            cancellationToken)));
}

await app.RunAsync();

public sealed record HistoryRequest(string SymbolName, int Days = 250);
