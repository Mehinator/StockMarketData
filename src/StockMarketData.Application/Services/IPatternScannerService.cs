using StockMarketData.Application.Models.Patterns;

namespace StockMarketData.Application.Services;

public interface IPatternScannerService
{
    Task<PatternScanResult> ScanAsync(CancellationToken cancellationToken);
}
