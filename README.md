# StockMarketData

نسخه اولیه جمع‌آوری داده بازار با .NET 10 و SQL Server.

## وضعیت فعلی

- API اول (`Symbols`): روزانه یک JSON کامل در `Ingestion.t_SymbolSnapshot`
- API سوم (`Indicators`): روزانه یک JSON کامل در `Ingestion.t_IndicatorSnapshot`
- API دوم (`History`): فعلاً پاسخ خام هر نماد در `Ingestion.t_ApiResponse`
- کنترل سهمیه روزانه: `Ingestion.t_ApiDailyUsage`
- ثبت اجرای عملیات: `Ingestion.t_SyncRun`

## تنظیم آماده تست

فایل `src/StockMarketData.Worker/appsettings.json` برای تست API اول آماده است:

```json
"Worker": {
  "Enabled": true,
  "Operation": "Symbols",
  "HistoryDays": 10,
  "Symbols": ["فملی", "فولاد"]
}
```

برای تست API دوم فقط مقدار `Operation` را به `History` تغییر دهید. در آن حالت دو درخواست، هرکدام برای ۱۰ روز، ارسال می‌شود.

## توکن

توکن داخل پروژه ذخیره نشده است. `UserSecretsId` پروژه Worker همان شناسه نسخه قبلی است؛ بنابراین اگر قبلاً این دستور را اجرا کرده‌اید، توکن باقی می‌ماند:

```powershell
dotnet user-secrets set "MarketDataProvider:Token" "YOUR_TOKEN" --project ".\src\StockMarketData.Worker\StockMarketData.Worker.csproj"
```

بررسی:

```powershell
dotnet user-secrets list --project ".\src\StockMarketData.Worker\StockMarketData.Worker.csproj"
```

## جایگزینی پروژه

1. Visual Studio را ببندید.
2. از پوشه فعلی نسخه پشتیبان بگیرید.
3. محتوای ZIP را در `E:\04-Repos\StockMarketData` جایگزین کنید.
4. دیتابیس فعلی را حذف یا دوباره ایجاد نکنید.
5. Solution را باز کنید و `StockMarketData.Worker` را Startup Project قرار دهید.
6. `Rebuild Solution` و سپس `Ctrl+F5` را اجرا کنید.

## بررسی SQL بعد از اجرای Symbols

```sql
SELECT
     SymbolSnapshotId
    ,SnapshotDate
    ,SnapshotDateFa
    ,LEN(ResponseJson) AS JsonLength
    ,ISJSON(ResponseJson) AS IsValidJson
FROM Ingestion.t_SymbolSnapshot
ORDER BY SymbolSnapshotId DESC;
```

```sql
SELECT
     ApiDailyUsageId
    ,UsageDate
    ,ReservedRequestCount
    ,UsedRequestCount
    ,FailedRequestCount
FROM Ingestion.t_ApiDailyUsage
ORDER BY ApiDailyUsageId DESC;
```

در اجرای موفق باید `ReservedRequestCount = 0` و `UsedRequestCount` یک واحد بیشتر شود.
