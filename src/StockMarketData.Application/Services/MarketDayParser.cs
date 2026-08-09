using System.Globalization;
using System.Text.Json;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models;
using StockMarketData.Domain.Entities.Market;

namespace StockMarketData.Application.Services;

public sealed class MarketDayParser(IMarketDayDataRepository repository) : IMarketDayParser
{
    public async Task<MarketDayParseResult> ParseAsync(
        long apiResponseId,
        DateOnly marketDate,
        string marketDateFa,
        CancellationToken cancellationToken)
    {
        var response = await repository.GetResponseAsync(apiResponseId, cancellationToken);
        if (response is null)
        {
            return new MarketDayParseResult(false, 0, 0, 0, 0, "پاسخ خام موردنظر پیدا نشد.");
        }

        if (string.IsNullOrWhiteSpace(response.ResponseBody))
        {
            const string error = "پاسخ خام بازار خالی است.";
            await repository.MarkParseFailedAsync(apiResponseId, error, cancellationToken);
            return new MarketDayParseResult(false, 0, 0, 0, 0, error);
        }

        try
        {
            using var document = JsonDocument.Parse(response.ResponseBody);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                const string error = "ریشه JSON بازار باید آرایه باشد.";
                await repository.MarkParseFailedAsync(apiResponseId, error, cancellationToken);
                return new MarketDayParseResult(false, 0, 0, 0, 0, error);
            }

            var receivedRowCount = document.RootElement.GetArrayLength();
            if (receivedRowCount == 0)
            {
                const string error = "پاسخ روز کاری خالی است؛ برای جلوگیری از ثبت تعطیلی اشتباه، روز Retry می‌شود.";
                await repository.MarkParseFailedAsync(apiResponseId, error, cancellationToken);
                return new MarketDayParseResult(false, 0, 0, 0, 0, error);
            }

            var rows = new List<DailySymbolMarketData>(receivedRowCount);
            var instrumentCodes = new HashSet<long>();
            var skipped = 0;
            var sourceRowNumber = 0;

            foreach (var element in document.RootElement.EnumerateArray())
            {
                sourceRowNumber++;

                if (element.ValueKind != JsonValueKind.Object ||
                    !TryGetInt64(element, "instance_code", out var instrumentCode) ||
                    instrumentCode <= 0)
                {
                    skipped++;
                    continue;
                }

                var symbolName = GetString(element, "name")?.Trim();
                if (string.IsNullOrWhiteSpace(symbolName))
                {
                    skipped++;
                    continue;
                }

                if (!instrumentCodes.Add(instrumentCode))
                {
                    throw new InvalidOperationException(
                        $"پاسخ بازار برای روز {marketDateFa} شامل instance_code تکراری {instrumentCode} است.");
                }

                rows.Add(new DailySymbolMarketData
                {
                    MarketDate = marketDate,
                    MarketDateFa = marketDateFa,
                    ApiResponseId = response.ApiResponseId,
                    SourceRowNumber = sourceRowNumber,
                    InstrumentCode = instrumentCode,
                    SymbolName = symbolName,
                    NamadCode = TrimOrNull(GetString(element, "namad_code")),
                    CompanyCode = TrimOrNull(GetString(element, "company_code")),
                    IndustryCode = TrimOrNull(GetString(element, "industry_code")),
                    SubIndustryCode = TrimOrNull(GetString(element, "sub_industry_code")),
                    FullName = TrimOrNull(GetString(element, "full_name")),
                    LatinName = TrimOrNull(GetString(element, "latin_name")),
                    TypeName = TrimOrNull(GetString(element, "type")),
                    SubTypeName = TrimOrNull(GetString(element, "sub_type")),
                    MarketName = TrimOrNull(GetString(element, "market")),
                    StateName = TrimOrNull(GetString(element, "state")),
                    LastUpdateTime = GetInt32(element, "last_update_time"),
                    SourceLastTradeDate = GetInt32(element, "last_trade_date"),
                    YesterdayPrice = GetInt64(element, "yesterday_price"),
                    FirstPrice = GetInt64(element, "first_price"),
                    LowPrice = GetInt64(element, "min_price"),
                    HighPrice = GetInt64(element, "max_price"),
                    ClosePrice = GetInt64(element, "close_price"),
                    ClosePriceChange = GetInt64(element, "close_price_change"),
                    ClosePriceChangePercent = GetDecimal(element, "close_price_change_percent", trimPercent: true),
                    FinalPrice = GetInt64(element, "final_price"),
                    FinalPriceChange = GetInt64(element, "final_price_change"),
                    FinalPriceChangePercent = GetDecimal(element, "final_price_change_percent", trimPercent: true),
                    Eps = GetInt64(element, "eps"),
                    PeRatio = GetDecimal(element, "P:E"),
                    FreeFloatPercent = GetDecimal(element, "free_float"),
                    BasisVolume = GetInt64(element, "basis_volume"),
                    AllStocks = GetInt64(element, "all_stocks"),
                    TradeVolume = GetInt64(element, "trade_volume"),
                    TradeValue = GetInt64(element, "trade_value"),
                    TradeNumber = GetInt64(element, "trade_number"),
                    MarketValue = GetInt64(element, "market_value"),
                    RealBuyCount = GetInt64(element, "real_buy_count"),
                    CorporateBuyCount = GetInt64(element, "co_buy_count"),
                    RealSellCount = GetInt64(element, "real_sell_count"),
                    CorporateSellCount = GetInt64(element, "co_sell_count"),
                    RealBuyVolume = GetInt64(element, "real_buy_volume"),
                    CorporateBuyVolume = GetInt64(element, "co_buy_volume"),
                    RealSellVolume = GetInt64(element, "real_sell_volume"),
                    CorporateSellVolume = GetInt64(element, "co_sell_volume"),
                    RealBuyValue = GetInt64(element, "real_buy_value"),
                    CorporateBuyValue = GetInt64(element, "co_buy_value"),
                    RealSellValue = GetInt64(element, "real_sell_value"),
                    CorporateSellValue = GetInt64(element, "co_sell_value"),
                    RecordJson = element.GetRawText(),
                    ReceivedAtUtc = response.ResponseReceivedAtUtc,
                    CreatedAtUtc = DateTimeOffset.UtcNow
                });
            }

            if (rows.Count == 0)
            {
                const string error = "هیچ ردیف معتبر بازار برای ذخیره پیدا نشد.";
                await repository.MarkParseFailedAsync(apiResponseId, error, cancellationToken);
                return new MarketDayParseResult(false, receivedRowCount, 0, 0, skipped, error);
            }

            var saveResult = await repository.SaveParsedAsync(response, rows, cancellationToken);
            return new MarketDayParseResult(
                true,
                receivedRowCount,
                saveResult.InsertedRowCount,
                saveResult.UpdatedRowCount,
                skipped,
                $"روز {marketDateFa}: {receivedRowCount} ردیف دریافت شد، {saveResult.InsertedRowCount} درج و {saveResult.UpdatedRowCount} به‌روزرسانی شد.");
        }
        catch (JsonException exception)
        {
            await repository.MarkParseFailedAsync(apiResponseId, exception.Message, cancellationToken);
            return new MarketDayParseResult(false, 0, 0, 0, 0, "JSON بازار معتبر نیست.");
        }
        catch (Exception exception)
        {
            await repository.MarkParseFailedAsync(apiResponseId, exception.Message, cancellationToken);
            return new MarketDayParseResult(false, 0, 0, 0, 0, exception.Message);
        }
    }

    private static string? GetString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var property) ||
            property.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        return property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : property.GetRawText();
    }

    private static string? TrimOrNull(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrWhiteSpace(trimmed) || trimmed == "-" ? null : trimmed;
    }

    private static long? GetInt64(JsonElement element, string propertyName) =>
        TryGetInt64(element, propertyName, out var value) ? value : null;

    private static bool TryGetInt64(JsonElement element, string propertyName, out long value)
    {
        value = default;
        if (!element.TryGetProperty(propertyName, out var property))
        {
            return false;
        }

        if (property.ValueKind == JsonValueKind.Number)
        {
            return property.TryGetInt64(out value);
        }

        if (property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var text = property.GetString()?.Trim();
        return long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    private static int? GetInt32(JsonElement element, string propertyName)
    {
        if (!TryGetInt64(element, propertyName, out var value) ||
            value is < int.MinValue or > int.MaxValue)
        {
            return null;
        }

        return (int)value;
    }

    private static decimal? GetDecimal(
        JsonElement element,
        string propertyName,
        bool trimPercent = false)
    {
        if (!element.TryGetProperty(propertyName, out var property))
        {
            return null;
        }

        if (property.ValueKind == JsonValueKind.Number && property.TryGetDecimal(out var numeric))
        {
            return numeric;
        }

        if (property.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var text = property.GetString()?.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (trimPercent)
        {
            text = text.TrimEnd('%').Trim();
        }

        return decimal.TryParse(
            text,
            NumberStyles.Number | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture,
            out var value)
            ? value
            : null;
    }
}
