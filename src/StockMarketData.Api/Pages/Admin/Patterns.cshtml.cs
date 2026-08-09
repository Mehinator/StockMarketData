using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using StockMarketData.Application.Models.Patterns;
using StockMarketData.Application.Options;
using StockMarketData.Application.Services;

namespace StockMarketData.Api.Pages.Admin;

public sealed class PatternsModel(
    IPatternScannerService scannerService,
    IOptions<PatternScannerOptions> options) : PageModel
{
    public PatternScanResult Result { get; private set; } = null!;
    public PatternScannerOptions Options { get; } = options.Value;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Result = await scannerService.ScanAsync(cancellationToken);
    }
}
