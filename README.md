# StockMarketData

پروژه اولیه دریافت و نگهداری داده‌های بازار با `.NET 10` و `SQL Server`.

## تصمیم فعلی ذخیره‌سازی

### API اطلاعات همه نمادها

برای هر روز فقط یک رکورد در جدول زیر ذخیره می‌شود:

```text
Ingestion.t_SymbolSnapshot
```

ستون‌ها:

```text
SymbolSnapshotId
SnapshotDate
SnapshotDateFa
ResponseJson
```

### API اندیکاتور همه نمادها

برای هر روز فقط یک رکورد در جدول زیر ذخیره می‌شود:

```text
Ingestion.t_IndicatorSnapshot
```

ستون‌ها:

```text
IndicatorSnapshotId
IndicatorDate
IndicatorDateFa
ResponseJson
```

روی تاریخ میلادی هر دو جدول Unique Constraint وجود دارد. در نتیجه اگر یک API در یک روز دوباره اجرا شود، رکورد تکراری ساخته نمی‌شود و JSON همان روز به‌روزرسانی خواهد شد.

تاریخ میلادی و شمسی براساس ساعت ایران محاسبه می‌شوند.

### API تاریخچه 250 روزه هر نماد

این API فعلاً به‌صورت پاسخ خام در `Ingestion.t_ApiResponse` ذخیره می‌شود. تبدیل آن به ردیف‌های روزانه هر نماد در مرحله بعد انجام خواهد شد.

## Schemaها

- `Ingestion`: دریافت داده و گزارش اجرای عملیات
- `Market`: مدل استاندارد داده بازار در مراحل بعد
- `Analytics`: اندیکاتورها، سیگنال‌ها و Backtestهای محاسبه‌شده توسط برنامه

## قاعده نام‌گذاری

- نام جدول: `t_` + نام موجودیت
- کلید اصلی: نام جدول بدون `t_` + `Id`

نمونه:

```text
Ingestion.t_SyncRun          -> SyncRunId
Ingestion.t_SymbolSnapshot   -> SymbolSnapshotId
Ingestion.t_IndicatorSnapshot -> IndicatorSnapshotId
```

## پیش‌نیازها

- .NET 10 SDK
- SQL Server
- PowerShell برای ذخیره امن Token

## راه‌اندازی دیتابیس جدید

اگر هنوز اسکریپت قبلی را اجرا نکرده‌اید، فقط این فایل را اجرا کنید:

```text
database/001_CreateInitialSchema.sql
```

## اصلاح دیتابیس قبلی

اگر نسخه قبلی پروژه را ساخته‌اید و اسکریپت `001` قدیمی را اجرا کرده‌اید، این فایل را اجرا کنید:

```text
database/002_SimplifyDailyJsonSnapshots.sql
```

این اسکریپت قبل از حذف ساختار قدیمی، خالی‌بودن دو جدول را کنترل می‌کند. اگر داده‌ای داخل آن‌ها باشد، عملیات متوقف می‌شود تا داده ناخواسته حذف نشود.

## تنظیم Connection String

مقدار پیش‌فرض:

```text
Server=.;Database=StockMarketData;Trusted_Connection=True;TrustServerCertificate=True;
```

در صورت نیاز مقدار `ConnectionStrings:StockMarketDb` را در `appsettings.json` تغییر دهید.

## تنظیم امن Token

توکن را داخل `appsettings.json` قرار ندهید.

در PowerShell:

```powershell
./scripts/set-secrets.ps1 -Token "NEW_TOKEN"
```

## Restore و Build

```powershell
dotnet restore StockMarketData.sln
dotnet build StockMarketData.sln
```

## اجرای API اطلاعات نمادها

در فایل زیر:

```text
src/StockMarketData.Worker/appsettings.json
```

تنظیم کنید:

```json
"Worker": {
  "Enabled": true,
  "Operation": "Symbols",
  "HistoryDays": 250,
  "Symbols": []
}
```

سپس:

```powershell
dotnet run --project src/StockMarketData.Worker
```

نتیجه در این جدول ذخیره می‌شود:

```text
Ingestion.t_SymbolSnapshot
```

## اجرای API اندیکاتورها

```json
"Worker": {
  "Enabled": true,
  "Operation": "Indicators",
  "HistoryDays": 250,
  "Symbols": []
}
```

سپس Worker را اجرا کنید. نتیجه در جدول زیر ذخیره می‌شود:

```text
Ingestion.t_IndicatorSnapshot
```

## کنترل نتیجه

```sql
SELECT TOP (10)
     SymbolSnapshotId
    ,SnapshotDate
    ,SnapshotDateFa
    ,LEN(ResponseJson) AS JsonLength
FROM Ingestion.t_SymbolSnapshot
ORDER BY SnapshotDate DESC;

SELECT TOP (10)
     IndicatorSnapshotId
    ,IndicatorDate
    ,IndicatorDateFa
    ,LEN(ResponseJson) AS JsonLength
FROM Ingestion.t_IndicatorSnapshot
ORDER BY IndicatorDate DESC;
```

## رفتار اجرای مجدد در همان روز

- درخواست جدید به API ارسال می‌شود و از سهمیه مصرف می‌کند.
- رکورد جدید در جدول روزانه ساخته نمی‌شود.
- `ResponseJson` رکورد همان روز به‌روزرسانی می‌شود.
- اجرای عملیات در `Ingestion.t_SyncRun` ثبت می‌شود.
