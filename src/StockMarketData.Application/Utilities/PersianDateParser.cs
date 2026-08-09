using System.Globalization;

namespace StockMarketData.Application.Utilities;

public static class PersianDateParser
{
    private static readonly PersianCalendar Calendar = new();

    public static bool TryParse(string? value, out DateOnly result)
    {
        result = default;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var normalized = NormalizeDigits(value.Trim()).Replace('-', '/');
        var parts = normalized.Split('/', StringSplitOptions.TrimEntries);
        if (parts.Length != 3 ||
            !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var year) ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var month) ||
            !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var day))
        {
            return false;
        }

        try
        {
            var gregorian = Calendar.ToDateTime(year, month, day, 0, 0, 0, 0);
            result = DateOnly.FromDateTime(gregorian);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }


    public static string Format(DateOnly value)
    {
        var dateTime = value.ToDateTime(TimeOnly.MinValue);
        return string.Format(
            CultureInfo.InvariantCulture,
            "{0:0000}/{1:00}/{2:00}",
            Calendar.GetYear(dateTime),
            Calendar.GetMonth(dateTime),
            Calendar.GetDayOfMonth(dateTime));
    }

    public static string Normalize(string value)
    {
        if (!TryParseParts(value, out var year, out var month, out var day))
        {
            throw new FormatException($"تاریخ شمسی «{value}» معتبر نیست.");
        }

        return $"{year:0000}/{month:00}/{day:00}";
    }

    private static bool TryParseParts(
        string value,
        out int year,
        out int month,
        out int day)
    {
        year = 0;
        month = 0;
        day = 0;

        var normalized = NormalizeDigits(value.Trim()).Replace('-', '/');
        var parts = normalized.Split('/', StringSplitOptions.TrimEntries);
        return parts.Length == 3 &&
               int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out year) &&
               int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out month) &&
               int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out day);
    }

    private static string NormalizeDigits(string value)
    {
        const string persian = "۰۱۲۳۴۵۶۷۸۹";
        const string arabic = "٠١٢٣٤٥٦٧٨٩";
        var buffer = value.ToCharArray();

        for (var index = 0; index < buffer.Length; index++)
        {
            var digitIndex = persian.IndexOf(buffer[index]);
            if (digitIndex < 0)
            {
                digitIndex = arabic.IndexOf(buffer[index]);
            }

            if (digitIndex >= 0)
            {
                buffer[index] = (char)('0' + digitIndex);
            }
        }

        return new string(buffer);
    }
}

