using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models;
using StockMarketData.Application.Options;
using StockMarketData.Application.Utilities;
using StockMarketData.Domain.Entities.Ingestion;

namespace StockMarketData.Application.Services;

public sealed class HistoryParser(
    IHistoryParsingRepository repository,
    IOptions<HistoryParsingOptions> options,
    ILogger<HistoryParser> logger) : IHistoryParser
{
    private readonly HistoryParsingOptions _options = options.Value;

    public async Task<HistoryParseResult> ParsePendingAsync(
        CancellationToken cancellationToken)
    {
        var batchSize = Math.Clamp(_options.BatchSize, 1, 2000);
        var responses = await repository.GetPendingResponsesAsync(
            batchSize,
            cancellationToken);

        var parsed = 0;
        var inserted = 0;
        var updated = 0;
        var failed = 0;

        foreach (var response in responses)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var symbolName = GetRequiredRequestKey(response);
                var expectedInstrumentCode =
                    await repository.GetExpectedInstrumentCodeAsync(
                        symbolName,
                        cancellationToken);

                var parseResult = ParseResponse(
                    response,
                    symbolName,
                    expectedInstrumentCode);

                if (parseResult.FilledInstrumentCodeCount > 0)
                {
                    logger.LogWarning(
                        "برای ApiResponseId={ApiResponseId} نماد {SymbolName}، " +
                        "فیلد instance_code در {MissingCount} ردیف از شناسه صف تکمیل شد.",
                        response.ApiResponseId,
                        symbolName,
                        parseResult.FilledInstrumentCodeCount);
                }

                var saveResult = await repository.SaveParsedAsync(
                    response,
                    parseResult.Rows,
                    cancellationToken);

                parsed++;
                inserted += saveResult.InsertedRowCount;
                updated += saveResult.UpdatedRowCount;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                failed++;
                logger.LogError(
                    exception,
                    "Parse پاسخ تاریخچه ApiResponseId={ApiResponseId} ناموفق بود.",
                    response.ApiResponseId);

                await repository.MarkParseFailedAsync(
                    response.ApiResponseId,
                    exception.Message,
                    cancellationToken);
            }
        }

        var succeeded = failed == 0;
        var message = responses.Count == 0
            ? "پاسخ خام پردازش‌نشده‌ای وجود ندارد."
            : $"Parse پایان یافت. پاسخ بررسی‌شده: {responses.Count}، موفق: {parsed}، ردیف جدید: {inserted}، به‌روزرسانی: {updated}، خطا: {failed}.";

        return new HistoryParseResult(
            succeeded,
            responses.Count,
            parsed,
            inserted,
            updated,
            failed,
            message);
    }

    private static ParsedResponseResult ParseResponse(
        ApiResponse response,
        string symbolName,
        long? expectedInstrumentCode)
    {
        if (string.IsNullOrWhiteSpace(response.ResponseBody))
        {
            throw new InvalidOperationException("بدنه پاسخ API خالی است.");
        }

        var json = response.ResponseBody.TrimStart(
            '\uFEFF',
            '\u200B',
            ' ',
            '\t',
            '\r',
            '\n');

        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("ریشه JSON تاریخچه باید آرایه باشد.");
        }

        var parsedItems = new List<ParsedHistoryItem>(
            document.RootElement.GetArrayLength());
        var rowNumber = 0;

        foreach (var item in document.RootElement.EnumerateArray())
        {
            rowNumber++;

            if (item.ValueKind != JsonValueKind.Object)
            {
                throw new JsonException($"ردیف {rowNumber} شیء JSON نیست.");
            }

            var tradeDateFaValue = GetRequiredText(item, "date", rowNumber);
            var tradeDateFa = PersianDateParser.Normalize(tradeDateFaValue);

            if (!PersianDateParser.TryParse(tradeDateFa, out var tradeDate))
            {
                throw new FormatException(
                    $"تاریخ ردیف {rowNumber} قابل تبدیل نیست: {tradeDateFaValue}");
            }

            parsedItems.Add(new ParsedHistoryItem(
                rowNumber,
                GetOptionalText(item, "instance_code"),
                tradeDate,
                tradeDateFa,
                item.GetRawText()));
        }

        if (parsedItems.Count == 0)
        {
            throw new InvalidOperationException("آرایه تاریخچه هیچ رکوردی ندارد.");
        }

        var responseInstrumentCodes = parsedItems
            .Where(x => !string.IsNullOrWhiteSpace(x.InstrumentCode))
            .Select(x => x.InstrumentCode!)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (responseInstrumentCodes.Length > 1)
        {
            throw new InvalidOperationException(
                "بیش از یک instance_code متفاوت در پاسخ تاریخچه مشاهده شد.");
        }

        var responseInstrumentCode = responseInstrumentCodes.SingleOrDefault();
        var expectedInstrumentCodeText = expectedInstrumentCode?.ToString(
            CultureInfo.InvariantCulture);

        if (expectedInstrumentCodeText is not null &&
            responseInstrumentCode is not null &&
            !string.Equals(
                expectedInstrumentCodeText,
                responseInstrumentCode,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"instance_code پاسخ ({responseInstrumentCode}) با شناسه صف " +
                $"({expectedInstrumentCodeText}) برای نماد {symbolName} مطابقت ندارد.");
        }

        var resolvedInstrumentCode =
            expectedInstrumentCodeText ??
            responseInstrumentCode ??
            throw new InvalidOperationException(
                $"برای نماد {symbolName} هیچ instance_code معتبری در صف یا پاسخ API وجود ندارد.");

        var rows = new List<SymbolHistory>(parsedItems.Count);
        var businessKeys = new HashSet<string>(StringComparer.Ordinal);
        var filledInstrumentCodeCount = 0;
        var createdAtUtc = DateTimeOffset.UtcNow;

        foreach (var item in parsedItems)
        {
            var instrumentCode = item.InstrumentCode;
            if (string.IsNullOrWhiteSpace(instrumentCode))
            {
                instrumentCode = resolvedInstrumentCode;
                filledInstrumentCodeCount++;
            }

            if (!string.Equals(
                instrumentCode,
                resolvedInstrumentCode,
                StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"instance_code ردیف {item.RowNumber} با شناسه نهایی نماد مطابقت ندارد.");
            }

            var businessKey = $"{instrumentCode}|{item.TradeDateFa}";
            if (!businessKeys.Add(businessKey))
            {
                throw new InvalidOperationException(
                    $"رکورد تکراری در پاسخ API برای {businessKey} مشاهده شد.");
            }

            rows.Add(new SymbolHistory
            {
                SyncRunId = response.SyncRunId,
                ApiResponseId = response.ApiResponseId,
                SourceRowNumber = item.RowNumber,
                InstrumentCode = instrumentCode,
                SymbolName = symbolName,
                TradeDate = item.TradeDate,
                TradeDateFa = item.TradeDateFa,
                RecordJson = item.RecordJson,
                ReceivedAtUtc = response.ResponseReceivedAtUtc,
                CreatedAtUtc = createdAtUtc
            });
        }

        return new ParsedResponseResult(rows, filledInstrumentCodeCount);
    }

    private static string GetRequiredRequestKey(ApiResponse response)
    {
        if (string.IsNullOrWhiteSpace(response.RequestKey))
        {
            throw new InvalidOperationException("نام نماد در RequestKey ثبت نشده است.");
        }

        return response.RequestKey.Trim();
    }

    private static string GetRequiredText(
        JsonElement item,
        string propertyName,
        int rowNumber)
    {
        var value = GetOptionalText(item, propertyName);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new JsonException(
                $"فیلد {propertyName} در ردیف {rowNumber} وجود ندارد یا خالی است.");
        }

        return value;
    }

    private static string? GetOptionalText(
        JsonElement item,
        string propertyName)
    {
        if (!item.TryGetProperty(propertyName, out var property) ||
            property.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        var value = property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : property.GetRawText();

        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private sealed record ParsedHistoryItem(
        int RowNumber,
        string? InstrumentCode,
        DateOnly TradeDate,
        string TradeDateFa,
        string RecordJson);

    private sealed record ParsedResponseResult(
        IReadOnlyList<SymbolHistory> Rows,
        int FilledInstrumentCodeCount);
}
