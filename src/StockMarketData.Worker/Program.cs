using StockMarketData.Application;
using StockMarketData.Infrastructure;
using StockMarketData.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<WorkerOptions>(
    builder.Configuration.GetSection(WorkerOptions.SectionName));

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

builder.Services.AddHostedService<IngestionWorker>();

await builder.Build().RunAsync();
