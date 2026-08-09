using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using StockMarketData.Application.Abstractions.External;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models;
using StockMarketData.Application.Utilities;
using StockMarketData.Domain.Entities.Ingestion;
using StockMarketData.Domain.Enums;

namespace StockMarketData.Application.Services;

public sealed class IngestionService(
    IMarketDataClient marketDataClient,
    IApiQuotaService apiQuotaService,
    ISyncRunRepository syncRunRepository,
    IApiResponseRepository apiResponseRepository,
    IDailyJsonSnapshotRepository dailyJsonSnapshotRepository) : IIngestionService
{
    public Task<IngestionResult> ImportSymbolsDailyAsync(CancellationToken cancellationToken) =>
        ExecuteDailyJsonAsync(
            SyncType.Symbols,
            marketDataClient.GetSymbolsAsync,
            dailyJsonSnapshotRepository.UpsertSymbolSnapshotAsync,
            cancellationToken);

    public Task<IngestionResult> ImportIndicatorsDailyAsync(CancellationToken cancellationToken) =>
        ExecuteDailyJsonAsync(
            SyncType.Indicators,
            marketDataClient.GetIndicatorsAsync,
            dailyJsonSnapshotRepository.UpsertIndicatorSnapshotAsync,
            cancellationToken);

    public Task<IngestionResult> ImportSymbolHistoryRawAsync(
        string symbolName,
        int days,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(symbolName);

        if (days is < 1 or > 250)
        {
            throw new ArgumentOutOfRangeException(nameof(days), "تعداد روز باید بین 1 تا 250 باشد.");
        }

        var normalizedSymbolName = symbolName.Trim();

        return ExecuteRawAsync(
            SyncType.SymbolHistory,
            ApiType.SymbolHistory,
            requestKey: normalizedSymbolName,
            requestParameters: $"name={normalizedSymbolName};days={days}",
            clientCall: token => marketDataClient.GetSymbolHistoryAsync(normalizedSymbolName, days, token),
            invalidJsonMessage: "پاسخ تاریخچه JSON معتبر نیست.",
            successMessage: "پاسخ خام تاریخچه نماد با موفقیت ذخیره شد.",
            cancellationToken);
    }

    public Task<IngestionResult> ImportMarketDayRawAsync(
        DateOnly marketDate,
        string marketDateFa,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(marketDateFa);

        return ExecuteRawAsync(
            SyncType.MarketDay,
            ApiType.MarketDay,
            requestKey: marketDateFa,
            requestParameters: $"all;type=0;time={marketDateFa}",
            clientCall: token => marketDataClient.GetMarketDayAsync(marketDateFa, token),
            invalidJsonMessage: $"پاسخ بازار روز {marketDateFa} JSON معتبر نیست.",
            successMessage: $"پاسخ خام بازار روز {marketDateFa} با موفقیت ذخیره شد.",
            cancellationToken);
    }

    private async Task<IngestionResult> ExecuteDailyJsonAsync(
        SyncType syncType,
        Func<CancellationToken, Task<ApiCallResult>> clientCall,
        Func<DateOnly, string, string, CancellationToken, Task<long>> saveSnapshot,
        CancellationToken cancellationToken)
    {
        var reservation = await ReserveQuotaAsync(cancellationToken);
        if (reservation is null)
        {
            return IngestionResult.QuotaLimitReached();
        }

        long? syncRunId = null;
        var requestAttempted = false;
        var quotaFinalized = false;

        try
        {
            syncRunId = await syncRunRepository.StartAsync(syncType, cancellationToken);

            requestAttempted = true;
            var apiCall = await clientCall(cancellationToken);
            var isValidJson = IsValidJson(apiCall.ResponseBody);

            await apiQuotaService.CommitAsync(
                reservation,
                !apiCall.IsSuccessStatusCode || !isValidJson,
                cancellationToken);
            quotaFinalized = true;

            if (!apiCall.IsSuccessStatusCode)
            {
                var error = $"وب‌سرویس کد HTTP {apiCall.StatusCode} برگرداند.";
                await syncRunRepository.FailAsync(syncRunId.Value, error, 1, cancellationToken);
                return new IngestionResult(false, false, syncRunId, null, apiCall.StatusCode, error);
            }

            if (!isValidJson)
            {
                const string error = "پاسخ وب‌سرویس JSON معتبر نیست و در جدول روزانه ذخیره نشد.";
                await syncRunRepository.FailAsync(syncRunId.Value, error, 1, cancellationToken);
                return new IngestionResult(false, false, syncRunId, null, apiCall.StatusCode, error);
            }

            var (gregorianDate, persianDate) = IranClock.GetIranDates(apiCall.ResponseReceivedAtUtc);
            var storedRecordId = await saveSnapshot(
                gregorianDate,
                persianDate,
                apiCall.ResponseBody,
                cancellationToken);

            await syncRunRepository.CompleteAsync(syncRunId.Value, 1, cancellationToken);

            return new IngestionResult(
                true,
                false,
                syncRunId,
                storedRecordId,
                apiCall.StatusCode,
                $"JSON روز {persianDate} با موفقیت ذخیره شد.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            if (syncRunId.HasValue)
            {
                await TryFailRunAsync(syncRunId.Value, "عملیات لغو شد.", requestAttempted ? 1 : 0);
            }

            throw;
        }
        catch (Exception exception)
        {
            if (syncRunId.HasValue)
            {
                await TryFailRunAsync(syncRunId.Value, exception.Message, requestAttempted ? 1 : 0);
            }

            return new IngestionResult(false, false, syncRunId, null, null, exception.Message);
        }
        finally
        {
            await FinalizeQuotaIfNeededAsync(
                reservation,
                requestAttempted,
                quotaFinalized);
        }
    }

    private async Task<IngestionResult> ExecuteRawAsync(
        SyncType syncType,
        ApiType apiType,
        string requestKey,
        string requestParameters,
        Func<CancellationToken, Task<ApiCallResult>> clientCall,
        string invalidJsonMessage,
        string successMessage,
        CancellationToken cancellationToken)
    {
        var reservation = await ReserveQuotaAsync(cancellationToken);
        if (reservation is null)
        {
            return IngestionResult.QuotaLimitReached();
        }

        long? syncRunId = null;
        var requestAttempted = false;
        var quotaFinalized = false;

        try
        {
            syncRunId = await syncRunRepository.StartAsync(syncType, cancellationToken);

            requestAttempted = true;
            var apiCall = await clientCall(cancellationToken);

            var isValidJson = IsValidJson(apiCall.ResponseBody);

            var apiResponse = new ApiResponse
            {
                SyncRunId = syncRunId.Value,
                ApiType = apiType,
                RequestKey = requestKey,
                RequestParameters = requestParameters,
                RequestedAtUtc = apiCall.RequestedAtUtc,
                ResponseReceivedAtUtc = apiCall.ResponseReceivedAtUtc,
                HttpStatusCode = apiCall.StatusCode,
                ResponseHash = CalculateSha256(apiCall.ResponseBody),
                ResponseBody = apiCall.ResponseBody,
                IsParsed = false,
                ParseError = apiCall.IsSuccessStatusCode && !isValidJson
                    ? "پاسخ HTTP موفق بود، اما محتوای آن JSON معتبر نیست."
                    : null,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };

            var apiResponseId = await apiResponseRepository.AddAsync(apiResponse, cancellationToken);
            await apiQuotaService.CommitAsync(
                reservation,
                !apiCall.IsSuccessStatusCode || !isValidJson,
                cancellationToken);
            quotaFinalized = true;

            if (!apiCall.IsSuccessStatusCode)
            {
                var error = $"وب‌سرویس کد HTTP {apiCall.StatusCode} برگرداند.";
                await syncRunRepository.FailAsync(syncRunId.Value, error, 1, cancellationToken);
                return new IngestionResult(false, false, syncRunId, apiResponseId, apiCall.StatusCode, error);
            }

            if (!isValidJson)
            {
                await syncRunRepository.FailAsync(syncRunId.Value, invalidJsonMessage, 1, cancellationToken);
                return new IngestionResult(false, false, syncRunId, apiResponseId, apiCall.StatusCode, invalidJsonMessage);
            }

            await syncRunRepository.CompleteAsync(syncRunId.Value, 1, cancellationToken);
            return new IngestionResult(
                true,
                false,
                syncRunId,
                apiResponseId,
                apiCall.StatusCode,
                successMessage);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            if (syncRunId.HasValue)
            {
                await TryFailRunAsync(syncRunId.Value, "عملیات لغو شد.", requestAttempted ? 1 : 0);
            }

            throw;
        }
        catch (Exception exception)
        {
            if (syncRunId.HasValue)
            {
                await TryFailRunAsync(syncRunId.Value, exception.Message, requestAttempted ? 1 : 0);
            }

            return new IngestionResult(false, false, syncRunId, null, null, exception.Message);
        }
        finally
        {
            await FinalizeQuotaIfNeededAsync(
                reservation,
                requestAttempted,
                quotaFinalized);
        }
    }

    private Task<QuotaReservation?> ReserveQuotaAsync(CancellationToken cancellationToken)
    {
        var (usageDate, _) = IranClock.GetIranDates(DateTimeOffset.UtcNow);
        return apiQuotaService.TryReserveAsync(usageDate, cancellationToken);
    }

    private async Task FinalizeQuotaIfNeededAsync(
        QuotaReservation reservation,
        bool requestAttempted,
        bool quotaFinalized)
    {
        if (quotaFinalized)
        {
            return;
        }

        if (requestAttempted)
        {
            await apiQuotaService.CommitAsync(
                reservation,
                failed: true,
                cancellationToken: CancellationToken.None);
        }
        else
        {
            await apiQuotaService.ReleaseAsync(reservation, CancellationToken.None);
        }
    }

    private async Task TryFailRunAsync(long syncRunId, string errorMessage, int requestCount)
    {
        try
        {
            await syncRunRepository.FailAsync(syncRunId, errorMessage, requestCount, CancellationToken.None);
        }
        catch
        {
            // خطای ثبت وضعیت نباید خطای اصلی را مخفی کند.
        }
    }

    private static bool IsValidJson(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return false;
        }

        try
        {
            using var _ = JsonDocument.Parse(content);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string CalculateSha256(string content)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(content));
        return Convert.ToHexString(hash);
    }
}
