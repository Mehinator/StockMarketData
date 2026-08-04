using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using StockMarketData.Api.Admin;
using StockMarketData.Application.Models;
using StockMarketData.Application.Services;

namespace StockMarketData.Api.Pages.Admin;

public sealed class IndexModel(
    IAdminDashboardService dashboardService,
    IAdminOperationDispatcher dispatcher,
    AdminOperationState operationState) : PageModel
{
    public AdminDashboardSnapshot Dashboard { get; private set; } = null!;
    public AdminOperationSnapshot Operation { get; private set; } = null!;

    [TempData]
    public string? UiMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Dashboard = await dashboardService.GetDashboardAsync(cancellationToken);
        Operation = operationState.GetSnapshot();
    }

    public IActionResult OnPostSymbols() =>
        Enqueue(AdminOperationType.SymbolsAndSeed, "دریافت نمادها و ساخت صف در پس‌زمینه شروع شد.");

    public IActionResult OnPostIndicators() =>
        Enqueue(AdminOperationType.Indicators, "دریافت اندیکاتورها در پس‌زمینه شروع شد.");

    public IActionResult OnPostSeedQueue() =>
        Enqueue(AdminOperationType.SeedQueue, "بازسازی صف از آخرین Snapshot شروع شد.");

    public IActionResult OnPostProcessQueue() =>
        Enqueue(AdminOperationType.ProcessHistoryQueue, "پردازش صف تاریخچه در پس‌زمینه شروع شد.");

    public IActionResult OnPostParseHistory() =>
        Enqueue(AdminOperationType.ParseHistory, "Parse پاسخ‌های خام تاریخچه در پس‌زمینه شروع شد.");

    public IActionResult OnPostDailyPipeline() =>
        Enqueue(AdminOperationType.DailyPipeline, "Pipeline روزانه در پس‌زمینه شروع شد.");

    public IActionResult OnPostRetryFailed() =>
        Enqueue(AdminOperationType.RetryFailed, "درخواست بازگرداندن خطاها به صف ثبت شد.");


    public IActionResult OnPostStop()
    {
        UiMessage = operationState.RequestStop()
            ? "درخواست توقف ثبت شد."
            : "در حال حاضر عملیات فعالی برای توقف وجود ندارد.";
        return RedirectToPage();
    }

    private IActionResult Enqueue(AdminOperationType operationType, string message)
    {
        var current = operationState.GetSnapshot();
        if (current.IsRunning)
        {
            UiMessage = $"در حال حاضر عملیات «{current.CurrentOperation}» در حال اجرا است.";
            return RedirectToPage();
        }

        UiMessage = dispatcher.TryEnqueue(operationType)
            ? message
            : "صف فرمان‌های مدیریتی پر است؛ چند لحظه بعد دوباره تلاش کنید.";

        return RedirectToPage();
    }
}
