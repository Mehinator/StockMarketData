using System.Text.Json;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models;
using StockMarketData.Application.Options;
using Microsoft.Extensions.Options;

namespace StockMarketData.Application.Services;

public sealed class SymbolQueueSeeder(
    ISymbolSnapshotReader symbolSnapshotReader,
    ISymbolHistoryQueueRepository queueRepository,
    IOptions<QueueProcessingOptions> options) : ISymbolQueueSeeder
{
    private readonly QueueProcessingOptions _options = options.Value;

    public async Task<QueueSeedResult> SeedFromLatestSnapshotAsync(
        CancellationToken cancellationToken)
    {
        ValidateOptions();

        var responseJson = await symbolSnapshotReader
            .GetLatestResponseJsonAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(responseJson))
        {
            return new QueueSeedResult(
                false,
                0,
                0,
                0,
                0,
                "هیچ Snapshot معتبری از اطلاعات نمادها برای ساخت صف وجود ندارد.");
        }

        try
        {
            using var document = JsonDocument.Parse(responseJson);
            var items = ResolveItems(document.RootElement).ToArray();

            var descriptors = new Dictionary<string, SymbolDescriptor>(StringComparer.Ordinal);
            var skippedCount = 0;

            foreach (var item in items)
            {
                if (item.ValueKind != JsonValueKind.Object)
                {
                    skippedCount++;
                    continue;
                }

                var symbolName = GetFlexibleString(item, "name")?.Trim();
                if (string.IsNullOrWhiteSpace(symbolName))
                {
                    skippedCount++;
                    continue;
                }

                var instanceCode = GetFlexibleInt64(item, "instance_code");
                var fullName = GetFlexibleString(item, "full_name")?.Trim();
                var descriptor = new SymbolDescriptor(instanceCode, symbolName, fullName);
                var key = instanceCode.HasValue
                    ? $"I:{instanceCode.Value}"
                    : $"N:{symbolName}";

                descriptors[key] = descriptor;
            }

            var result = await queueRepository.UpsertSymbolsAsync(
                descriptors.Values.ToArray(),
                _options.HistoryDays,
                cancellationToken);

            return result with
            {
                SourceCount = items.Length,
                SkippedCount = result.SkippedCount + skippedCount,
                Message = $"صف از آخرین Snapshot به‌روزرسانی شد. جدید: {result.InsertedCount}، به‌روزرسانی: {result.UpdatedCount}، ردشده: {result.SkippedCount + skippedCount}."
            };
        }
        catch (JsonException exception)
        {
            return new QueueSeedResult(
                false,
                0,
                0,
                0,
                0,
                $"JSON آخرین Snapshot قابل پردازش نیست: {exception.Message}");
        }
    }

    private static IEnumerable<JsonElement> ResolveItems(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Array)
        {
            return root.EnumerateArray();
        }

        if (root.ValueKind == JsonValueKind.Object)
        {
            foreach (var propertyName in new[] { "data", "result", "items", "symbols" })
            {
                if (TryGetPropertyIgnoreCase(root, propertyName, out var property) &&
                    property.ValueKind == JsonValueKind.Array)
                {
                    return property.EnumerateArray();
                }
            }

            foreach (var property in root.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.Array)
                {
                    return property.Value.EnumerateArray();
                }
            }
        }

        throw new JsonException("ساختار پاسخ API نمادها آرایه قابل شناسایی ندارد.");
    }

    private static string? GetFlexibleString(JsonElement element, string propertyName)
    {
        if (!TryGetPropertyIgnoreCase(element, propertyName, out var property))
        {
            return null;
        }

        return property.ValueKind switch
        {
            JsonValueKind.String => property.GetString(),
            JsonValueKind.Number => property.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => null
        };
    }

    private static long? GetFlexibleInt64(JsonElement element, string propertyName)
    {
        if (!TryGetPropertyIgnoreCase(element, propertyName, out var property))
        {
            return null;
        }

        if (property.ValueKind == JsonValueKind.Number && property.TryGetInt64(out var number))
        {
            return number;
        }

        if (property.ValueKind == JsonValueKind.String &&
            long.TryParse(property.GetString(), out number))
        {
            return number;
        }

        return null;
    }

    private static bool TryGetPropertyIgnoreCase(
        JsonElement element,
        string propertyName,
        out JsonElement propertyValue)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                propertyValue = property.Value;
                return true;
            }
        }

        propertyValue = default;
        return false;
    }

    private void ValidateOptions()
    {
        if (_options.HistoryDays is < 1 or > 250)
        {
            throw new InvalidOperationException(
                "QueueProcessing:HistoryDays باید بین 1 تا 250 باشد.");
        }
    }
}
