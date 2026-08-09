namespace StockMarketData.Infrastructure.External.CalendarData;

internal static class OfficialIranCalendar1404Data
{
    internal const int PersianYear = 1404;
    internal const string SourceTitle = "تقویم رسمی کشور ۱۴۰۴ - نسخه نهایی - شورای مرکز تقویم مؤسسه ژئوفیزیک دانشگاه تهران";

    internal static readonly IReadOnlyDictionary<string, string> OfficialHolidayReasons =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["1404/01/01"] = "آغاز نوروز",
            ["1404/01/02"] = "شهادت امام علی (ع) و عید نوروز",
            ["1404/01/03"] = "عید نوروز",
            ["1404/01/04"] = "عید نوروز",
            ["1404/01/11"] = "عید سعید فطر",
            ["1404/01/12"] = "تعطیل عید سعید فطر و روز جمهوری اسلامی ایران",
            ["1404/01/13"] = "روز طبیعت",
            ["1404/02/04"] = "شهادت امام جعفر صادق (ع)",
            ["1404/03/14"] = "رحلت امام خمینی",
            ["1404/03/15"] = "قیام ۱۵ خرداد",
            ["1404/03/16"] = "عید سعید قربان",
            ["1404/03/24"] = "عید سعید غدیر خم",
            ["1404/04/14"] = "تاسوعای حسینی",
            ["1404/04/15"] = "عاشورای حسینی",
            ["1404/05/23"] = "اربعین حسینی",
            ["1404/05/31"] = "رحلت پیامبر اکرم (ص) و شهادت امام حسن مجتبی (ع)",
            ["1404/06/02"] = "شهادت امام رضا (ع)",
            ["1404/06/10"] = "شهادت امام حسن عسکری (ع)",
            ["1404/06/19"] = "ولادت پیامبر اکرم (ص) و امام جعفر صادق (ع)",
            ["1404/09/03"] = "شهادت حضرت فاطمه زهرا (س)",
            ["1404/10/13"] = "ولادت امام علی (ع) و روز پدر",
            ["1404/10/27"] = "مبعث پیامبر اکرم (ص)",
            ["1404/11/15"] = "ولادت حضرت قائم (عج) و نیمه شعبان",
            ["1404/11/22"] = "پیروزی انقلاب اسلامی ایران",
            ["1404/12/20"] = "شهادت امام علی (ع)",
            ["1404/12/29"] = "روز ملی شدن صنعت نفت ایران"
        };

    internal static string? GetHijriDateText(int month, int day)
    {
        HijriSegment[] segments = month switch
        {
            1 => [new(1, 20, "رمضان", 1446), new(11, 1, "شوال", 1446)],
            2 => [new(1, 22, "شوال", 1446), new(9, 1, "ذی‌القعده", 1446)],
            3 => [new(1, 24, "ذی‌القعده", 1446), new(7, 1, "ذی‌الحجه", 1446)],
            4 => [new(1, 26, "ذی‌الحجه", 1446), new(6, 1, "محرم", 1447)],
            5 => [new(1, 27, "محرم", 1447), new(4, 1, "صفر", 1447)],
            6 => [new(1, 29, "صفر", 1447), new(3, 1, "ربیع‌الاول", 1447)],
            7 => [new(1, 30, "ربیع‌الاول", 1447), new(2, 1, "ربیع‌الثانی", 1447)],
            8 => [new(1, 1, "جمادی‌الاول", 1447)],
            9 => [new(1, 1, "جمادی‌الثانی", 1447)],
            10 => [new(1, 1, "رجب", 1447)],
            11 => [new(1, 1, "شعبان", 1447), new(30, 1, "رمضان", 1447)],
            12 => [new(1, 2, "رمضان", 1447)],
            _ => []
        };

        if (segments.Length == 0)
        {
            return null;
        }

        var segment = segments.LastOrDefault(x => day >= x.PersianStartDay);
        if (segment is null)
        {
            return null;
        }

        var hijriDay = segment.HijriStartDay + (day - segment.PersianStartDay);
        return $"{hijriDay} {segment.HijriMonth} {segment.HijriYear}";
    }

    private sealed record HijriSegment(
        int PersianStartDay,
        int HijriStartDay,
        string HijriMonth,
        int HijriYear);
}
