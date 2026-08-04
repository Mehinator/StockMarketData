using System.Net;
using Microsoft.Extensions.Options;
using StockMarketData.Api;
using StockMarketData.Api.Admin;
using StockMarketData.Application;
using StockMarketData.Application.Services;
using StockMarketData.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ManualIngestionOptions>(
    builder.Configuration.GetSection(ManualIngestionOptions.SectionName));
builder.Services.Configure<DailySchedulerOptions>(
    builder.Configuration.GetSection(DailySchedulerOptions.SectionName));

builder.Services
    .AddApplication(builder.Configuration)
    .AddInfrastructure(builder.Configuration);

builder.Services.AddRazorPages();
builder.Services.AddHealthChecks();

builder.Services.AddSingleton<AdminOperationState>();
builder.Services.AddSingleton<AdminOperationQueue>();
builder.Services.AddSingleton<IAdminOperationDispatcher>(serviceProvider =>
    serviceProvider.GetRequiredService<AdminOperationQueue>());
builder.Services.AddHostedService<AdminOperationBackgroundService>();
builder.Services.AddHostedService<DailySchedulerBackgroundService>();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseStaticFiles();

// پنل فعلی ابزار مدیریتی محلی است و از شبکه بیرونی قابل دسترسی نیست.
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/admin") &&
        context.Connection.RemoteIpAddress is not null &&
        !IPAddress.IsLoopback(context.Connection.RemoteIpAddress))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsync("Admin UI is available only on localhost.");
        return;
    }

    await next();
});

app.MapHealthChecks("/health");
app.MapRazorPages();
app.MapGet("/", () => Results.Redirect("/admin"));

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
        IIngestionOrchestrationService service,
        CancellationToken cancellationToken) =>
        Results.Ok(await service.ImportSymbolsAndSeedQueueAsync(cancellationToken)));

    group.MapPost("/indicators", async (
        IIngestionOrchestrationService service,
        CancellationToken cancellationToken) =>
        Results.Ok(await service.ImportIndicatorsAsync(cancellationToken)));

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

public sealed record HistoryRequest(string SymbolName, int Days = 10);
