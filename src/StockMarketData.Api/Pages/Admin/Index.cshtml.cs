using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using StockMarketData.Api.Admin;
using StockMarketData.Application.Models;
using StockMarketData.Application.Services;
using StockMarketData.Application.Utilities;

namespace StockMarketData.Api.Pages.Admin;

public sealed class IndexModel(
    IAdminDashboardService dashboardService,
    IAdminOperationDispatcher dispatcher,
    AdminOperationState operationState) : PageModel
{
    public AdminDashboardSnapshot Dashboard { get; private set; } = null!;
    public AdminOperationSnapshot Operation { get; private set; } = null!;

    [BindProperty]
    public string? FromDateFa { get; set; }

    [BindProperty]
    public string? ToDateFa { get; set; }

    [TempData]
    public string? UiMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Dashboard = await dashboardService.GetDashboardAsync(cancellationToken);
        Operation = operationState.GetSnapshot();
        ToDateFa = PersianDateParser.Format(DateOnly.FromDateTime(Dashboard.GeneratedAtIran.DateTime));
    }

    public IActionResult OnPostSyncRange()
    {
        if (!PersianDateParser.TryParse(FromDateFa, out var fromDate))
        {
            UiMessage = "تاریخ شروع معتبر نیست. نمونه: 1405/04/30";
            return RedirectToPage();
        }

        if (!PersianDateParser.TryParse(ToDateFa, out var toDate))
        {
            UiMessage = "تاریخ پایان معتبر نیست. نمونه: 1405/05/18";
            return RedirectToPage();
        }

        if (fromDate > toDate)
        {
            UiMessage = "تاریخ شروع نمی‌تواند بعد از تاریخ پایان باشد.";
            return RedirectToPage();
        }

        var today = DateOnly.FromDateTime(IranClock.GetIranNow().DateTime);
        if (toDate > today)
        {
            UiMessage = "تاریخ پایان نمی‌تواند بعد از امروز ایران باشد.";
            return RedirectToPage();
        }

        var normalizedFrom = PersianDateParser.Format(fromDate);
        var normalizedTo = PersianDateParser.Format(toDate);
        return Enqueue(
            new AdminOperationRequest(
                AdminOperationType.SyncMarketRange,
                normalizedFrom,
                normalizedTo),
            $"همگام‌سازی بازار از {normalizedFrom} تا {normalizedTo} شروع شد.");
    }

    public IActionResult OnPostSyncThroughToday() =>
        Enqueue(
            new AdminOperationRequest(AdminOperationType.SyncMarketThroughToday),
            "همگام‌سازی روزهای ناقص تا امروز شروع شد.");

    public IActionResult OnPostSymbols() =>
        Enqueue(
            new AdminOperationRequest(AdminOperationType.SymbolsAndSeed),
            "دریافت نمادها و ساخت صف قدیمی شروع شد.");

    public IActionResult OnPostIndicators() =>
        Enqueue(
            new AdminOperationRequest(AdminOperationType.Indicators),
            "دریافت اندیکاتورهای SourceArena شروع شد.");

    public IActionResult OnPostSeedQueue() =>
        Enqueue(
            new AdminOperationRequest(AdminOperationType.SeedQueue),
            "بازسازی صف قدیمی از آخرین Snapshot شروع شد.");

    public IActionResult OnPostProcessQueue() =>
        Enqueue(
            new AdminOperationRequest(AdminOperationType.ProcessHistoryQueue),
            "پردازش صف تاریخچه قدیمی شروع شد.");

    public IActionResult OnPostParseHistory() =>
        Enqueue(
            new AdminOperationRequest(AdminOperationType.ParseHistory),
            "Parse پاسخ‌های خام تاریخچه قدیمی شروع شد.");

    public IActionResult OnPostDailyPipeline() =>
        Enqueue(
            new AdminOperationRequest(AdminOperationType.DailyPipeline),
            "Pipeline روزانه شروع شد.");

    public IActionResult OnPostRetryFailed() =>
        Enqueue(
            new AdminOperationRequest(AdminOperationType.RetryFailed),
            "درخواست بازگرداندن خطاهای صف قدیمی ثبت شد.");

    public IActionResult OnPostStop()
    {
        UiMessage = operationState.RequestStop()
            ? "درخواست توقف ثبت شد."
            : "در حال حاضر عملیات فعالی برای توقف وجود ندارد.";
        return RedirectToPage();
    }

    private IActionResult Enqueue(AdminOperationRequest request, string message)
    {
        var current = operationState.GetSnapshot();
        if (current.IsRunning)
        {
            UiMessage = $"در حال حاضر عملیات «{current.CurrentOperation}» در حال اجرا است.";
            return RedirectToPage();
        }

        UiMessage = dispatcher.TryEnqueue(request)
            ? message
            : "صف فرمان‌های مدیریتی پر است؛ چند لحظه بعد دوباره تلاش کنید.";

        return RedirectToPage();
    }
}
