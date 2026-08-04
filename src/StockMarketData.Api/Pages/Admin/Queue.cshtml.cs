using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using StockMarketData.Application.Models;
using StockMarketData.Application.Services;
using StockMarketData.Domain.Enums;

namespace StockMarketData.Api.Pages.Admin;

public sealed class QueueModel(
    IAdminDashboardService dashboardService) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public int PageSize { get; set; } = 50;

    [BindProperty(SupportsGet = true)]
    public int? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }


    public IReadOnlyList<SelectListItem> StatusOptions { get; } =
        new[]
        {
            new SelectListItem("در انتظار", "0"),
            new SelectListItem("در حال پردازش", "1"),
            new SelectListItem("تکمیل‌شده", "2"),
            new SelectListItem("در انتظار تلاش مجدد", "3"),
            new SelectListItem("ناموفق", "4")
        };

    public IReadOnlyList<SelectListItem> PageSizeOptions { get; } =
        new[]
        {
            new SelectListItem("۲۵ ردیف", "25"),
            new SelectListItem("۵۰ ردیف", "50"),
            new SelectListItem("۱۰۰ ردیف", "100")
        };

    public PagedResult<QueueItemSummary> Result { get; private set; } = null!;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        PageNumber = Math.Max(1, PageNumber);
        PageSize = PageSize is 25 or 50 or 100 ? PageSize : 50;

        SymbolHistoryQueueStatus? status = null;
        if (Status is >= 0 and <= 4)
        {
            status = (SymbolHistoryQueueStatus)(byte)Status.Value;
        }

        Result = await dashboardService.GetQueuePageAsync(
            PageNumber,
            PageSize,
            status,
            Search,
            cancellationToken);
    }
}
