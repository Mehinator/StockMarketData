using Microsoft.Extensions.Options;
using StockMarketData.Application.Abstractions.External;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models;
using StockMarketData.Application.Options;
using StockMarketData.Application.Utilities;

namespace StockMarketData.Application.Services;

public sealed class MarketDaySyncService(
    IMarketDayQueueRepository queueRepository,
    IIngestionService ingestionService,
    IMarketDayParser parser,
    IIranCalendarProvider iranCalendarProvider,
    IOptions<MarketDayProcessingOptions> options) : IMarketDaySyncService
{
    private readonly MarketDayProcessingOptions _options = options.Value;

    public async Task<MarketDaySyncResult> SyncRangeAsync(
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken)
    {
        _options.Validate();

        if (fromDate > toDate)
        {
            return EmptyFailure("تاریخ شروع نمی‌تواند بعد از تاریخ پایان باشد.");
        }

        var iranNow = IranClock.GetIranNow();
        var today = DateOnly.FromDateTime(iranNow.DateTime);
        if (toDate > today)
        {
            return EmptyFailure("تاریخ پایان نمی‌تواند بعد از امروز ایران باشد.");
        }

        var effectiveToDate = GetLatestEligibleDate(iranNow, toDate);
        if (fromDate > effectiveToDate)
        {
            return new MarketDaySyncResult(
                true, false, 0, 0, 0, 0, 0, 0, 0, 0, 0,
                "داده نهایی روز جاری هنوز آماده نیست؛ پس از ساعت تنظیم‌شده ایران دوباره اجرا کنید.");
        }

        var closedDates = BuildClosedDateSet();
        var seeds = new List<MarketDaySeed>();

        for (var date = fromDate; date <= effectiveToDate; date = date.AddDays(1))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var dateFa = PersianDateParser.Format(date);
            var isClosed = IsLocallyClosedDay(date, dateFa, closedDates);

            if (!isClosed)
            {
                var calendarDay = await iranCalendarProvider.TryGetDayAsync(
                    date,
                    cancellationToken);
                isClosed = calendarDay?.IsHoliday == true;
            }

            seeds.Add(new MarketDaySeed(date, dateFa, isClosed));
        }

        await queueRepository.SeedAsync(seeds, cancellationToken);

        var requested = 0;
        var completed = 0;
        var closed = seeds.Count(x => x.IsClosed);
        var failed = 0;
        var receivedRows = 0;
        var insertedRows = 0;
        var updatedRows = 0;
        var skippedRows = 0;
        var quotaExceeded = false;
        var firstNetworkRequest = true;

        foreach (var seed in seeds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (seed.IsClosed)
            {
                continue;
            }

            if (requested >= _options.MaxRequestsPerRun)
            {
                break;
            }

            var now = DateTimeOffset.UtcNow;
            var claim = await queueRepository.TryClaimAsync(
                seed.MarketDate,
                now,
                TimeSpan.FromMinutes(_options.StaleProcessingMinutes),
                cancellationToken);

            if (claim is null)
            {
                continue;
            }

            if (!firstNetworkRequest && _options.DelayBetweenRequestsMilliseconds > 0)
            {
                await Task.Delay(
                    _options.DelayBetweenRequestsMilliseconds,
                    cancellationToken);
            }

            firstNetworkRequest = false;

            var ingestionResult = await ingestionService.ImportMarketDayRawAsync(
                claim.MarketDate,
                claim.MarketDateFa,
                cancellationToken);

            if (ingestionResult.QuotaExceeded)
            {
                await queueRepository.ReleaseClaimAsync(
                    claim.MarketDayQueueId,
                    CancellationToken.None);
                quotaExceeded = true;
                break;
            }

            requested++;

            if (!ingestionResult.Succeeded || !ingestionResult.StoredRecordId.HasValue)
            {
                failed++;
                await queueRepository.MarkFailureAsync(
                    claim.MarketDayQueueId,
                    ingestionResult.StoredRecordId,
                    ingestionResult.HttpStatusCode,
                    ingestionResult.Message,
                    _options.MaxAttempts,
                    DateTimeOffset.UtcNow.AddMinutes(_options.RetryDelayMinutes),
                    CancellationToken.None);
                continue;
            }

            var parseResult = await parser.ParseAsync(
                ingestionResult.StoredRecordId.Value,
                claim.MarketDate,
                claim.MarketDateFa,
                cancellationToken);

            if (!parseResult.Succeeded)
            {
                failed++;
                await queueRepository.MarkFailureAsync(
                    claim.MarketDayQueueId,
                    ingestionResult.StoredRecordId,
                    ingestionResult.HttpStatusCode,
                    parseResult.Message,
                    _options.MaxAttempts,
                    DateTimeOffset.UtcNow.AddMinutes(_options.RetryDelayMinutes),
                    CancellationToken.None);
                continue;
            }

            await queueRepository.MarkCompletedAsync(
                claim.MarketDayQueueId,
                ingestionResult.StoredRecordId.Value,
                ingestionResult.HttpStatusCode,
                parseResult,
                cancellationToken);

            completed++;
            receivedRows += parseResult.ReceivedRowCount;
            insertedRows += parseResult.InsertedRowCount;
            updatedRows += parseResult.UpdatedRowCount;
            skippedRows += parseResult.SkippedRowCount;
        }

        var succeeded = failed == 0;
        var message = BuildMessage(
            fromDate,
            effectiveToDate,
            seeds.Count,
            requested,
            completed,
            closed,
            failed,
            receivedRows,
            quotaExceeded);

        return new MarketDaySyncResult(
            succeeded,
            quotaExceeded,
            seeds.Count,
            requested,
            completed,
            closed,
            failed,
            receivedRows,
            insertedRows,
            updatedRows,
            skippedRows,
            message);
    }

    public async Task<MarketDaySyncResult> SyncThroughTodayAsync(
        CancellationToken cancellationToken)
    {
        _options.Validate();
        var iranNow = IranClock.GetIranNow();
        var today = DateOnly.FromDateTime(iranNow.DateTime);
        var latestEligibleDate = GetLatestEligibleDate(iranNow, today);
        var earliestIncomplete = await queueRepository.GetEarliestIncompleteDateAsync(cancellationToken);
        var latestTracked = await queueRepository.GetLatestTrackedDateAsync(cancellationToken);

        var fromDate = earliestIncomplete
            ?? (latestTracked.HasValue ? latestTracked.Value.AddDays(1) : latestEligibleDate);

        if (fromDate > latestEligibleDate)
        {
            return new MarketDaySyncResult(
                true,
                false,
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                "داده‌های بازار تا امروز همگام هستند.");
        }

        return await SyncRangeAsync(fromDate, latestEligibleDate, cancellationToken);
    }

    private DateOnly GetLatestEligibleDate(DateTimeOffset iranNow, DateOnly requestedToDate)
    {
        var today = DateOnly.FromDateTime(iranNow.DateTime);
        if (requestedToDate < today)
        {
            return requestedToDate;
        }

        var readyTime = new TimeOnly(
            _options.CurrentDayReadyHourIran,
            _options.CurrentDayReadyMinuteIran);

        return TimeOnly.FromDateTime(iranNow.DateTime) >= readyTime
            ? today
            : today.AddDays(-1);
    }

    private HashSet<string> BuildClosedDateSet()
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        foreach (var configuredDate in _options.ClosedDatesFa)
        {
            if (string.IsNullOrWhiteSpace(configuredDate))
            {
                continue;
            }

            result.Add(PersianDateParser.Normalize(configuredDate));
        }

        return result;
    }

    private static bool IsLocallyClosedDay(
        DateOnly date,
        string dateFa,
        HashSet<string> configuredClosedDates) =>
        date.DayOfWeek is DayOfWeek.Thursday or DayOfWeek.Friday ||
        configuredClosedDates.Contains(dateFa);

    private static MarketDaySyncResult EmptyFailure(string message) =>
        new(false, false, 0, 0, 0, 0, 0, 0, 0, 0, 0, message);

    private static string BuildMessage(
        DateOnly fromDate,
        DateOnly toDate,
        int tracked,
        int requested,
        int completed,
        int closed,
        int failed,
        int receivedRows,
        bool quotaExceeded)
    {
        var quotaMessage = quotaExceeded
            ? " سهمیه امروز تمام شد؛ ادامه بازه در اجرای بعدی انجام می‌شود."
            : string.Empty;

        return $"همگام‌سازی {PersianDateParser.Format(fromDate)} تا {PersianDateParser.Format(toDate)}: " +
               $"{tracked} روز بررسی شد، {closed} روز تعطیل، {requested} درخواست، " +
               $"{completed} روز تکمیل، {failed} خطا و {receivedRows} ردیف دریافت شد.{quotaMessage}";
    }
}
