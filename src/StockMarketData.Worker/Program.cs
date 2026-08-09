using Quartz;
using StockMarketData.Application;
using StockMarketData.Infrastructure;
using StockMarketData.Worker;
using StockMarketData.Worker.Jobs;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "StockMarketData.Worker";
});

builder.Services.Configure<WorkerOptions>(
    builder.Configuration.GetSection(WorkerOptions.SectionName));
builder.Services.Configure<SchedulerOptions>(
    builder.Configuration.GetSection(SchedulerOptions.SectionName));

builder.Services
    .AddApplication(builder.Configuration)
    .AddInfrastructure(builder.Configuration);

var connectionString = builder.Configuration.GetConnectionString("StockMarketDb")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:StockMarketDb تنظیم نشده است.");

var schedulerOptions = new SchedulerOptions();
builder.Configuration
    .GetSection(SchedulerOptions.SectionName)
    .Bind(schedulerOptions);
schedulerOptions.Validate();

builder.Services.AddScoped<DailyMarketPipelineJob>();

builder.Services.AddQuartz(quartz =>
{
    quartz.SchedulerName = "StockMarketDataScheduler";
    quartz.SchedulerId = "StockMarketDataWorker";

    quartz.UseDefaultThreadPool(threadPool =>
    {
        threadPool.MaxConcurrency = schedulerOptions.MaxConcurrency;
    });

    quartz.UsePersistentStore(store =>
    {
        store.PerformSchemaValidation = true;
        store.UseProperties = true;
        store.RetryInterval = TimeSpan.FromSeconds(15);

        store.UseSqlServer(sqlServer =>
        {
            sqlServer.ConnectionString = connectionString;
            sqlServer.TablePrefix = "QRTZ_";
        });

        store.UseSystemTextJsonSerializer();
    });

    if (!schedulerOptions.Enabled)
    {
        return;
    }

    var timeZone = QuartzTimeZoneResolver.Resolve(
        schedulerOptions.TimeZoneId);

    var jobKey = new JobKey(
        DailyMarketPipelineJob.JobName,
        DailyMarketPipelineJob.JobGroup);

    quartz.AddJob<DailyMarketPipelineJob>(job => job
        .WithIdentity(jobKey)
        .WithDescription("Stock market daily ingestion pipeline"));

    quartz.AddTrigger(trigger => trigger
        .WithIdentity(
            DailyMarketPipelineJob.TriggerName,
            DailyMarketPipelineJob.TriggerGroup)
        .ForJob(jobKey)
        .WithDescription("Daily pipeline at 15:10 Iran time")
        .WithCronSchedule(
            schedulerOptions.DailyPipelineCron,
            cron => cron
                .InTimeZone(timeZone)
                .WithMisfireHandlingInstructionFireAndProceed()));
});

builder.Services.AddQuartzHostedService(options =>
{
    options.WaitForJobsToComplete = true;
});

builder.Services.AddHostedService<WorkerMonitoringBackgroundService>();

var host = builder.Build();

// Must complete before Quartz starts because Quartz validates QRTZ_* at host startup.
await host.Services.InitializeStockMarketDatabaseAsync();

await host.RunAsync();
