using Microsoft.Extensions.Options;
using StockMarketData.Application.Utilities;

namespace StockMarketData.Api.Admin;

public sealed class DailySchedulerBackgroundService(
    IOptions<DailySchedulerOptions> options,
    IAdminOperationDispatcher dispatcher,
    ILogger<DailySchedulerBackgroundService> logger) : BackgroundService
{
    private readonly DailySchedulerOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        ValidateOptions();

        if (!_options.Enabled)
        {
            logger.LogInformation("زمان‌بندی خودکار روزانه غیرفعال است.");
            return;
        }

        var firstIteration = true;

        while (!stoppingToken.IsCancellationRequested)
        {
            var nowIran = IranClock.GetIranNow();
            var targetIran = new DateTimeOffset(
                nowIran.Year,
                nowIran.Month,
                nowIran.Day,
                _options.IranHour,
                _options.IranMinute,
                0,
                nowIran.Offset);

            if (targetIran <= nowIran)
            {
                if (firstIteration && _options.RunOnStartupAfterScheduledTime)
                {
                    targetIran = nowIran.AddSeconds(5);
                }
                else
                {
                    targetIran = targetIran.AddDays(1);
                }
            }

            firstIteration = false;
            var delay = targetIran - nowIran;

            logger.LogInformation(
                "اجرای بعدی Pipeline روزانه در {TargetIran} به وقت ایران برنامه‌ریزی شد.",
                targetIran);

            await Task.Delay(delay, stoppingToken);

            if (!dispatcher.TryEnqueue(new AdminOperationRequest(AdminOperationType.DailyPipeline)))
            {
                logger.LogWarning("امکان افزودن Pipeline روزانه به صف فرمان‌ها وجود نداشت.");
            }
        }
    }

    private void ValidateOptions()
    {
        if (_options.IranHour is < 0 or > 23)
        {
            throw new InvalidOperationException("DailyScheduler:IranHour باید بین 0 تا 23 باشد.");
        }

        if (_options.IranMinute is < 0 or > 59)
        {
            throw new InvalidOperationException("DailyScheduler:IranMinute باید بین 0 تا 59 باشد.");
        }
    }
}
