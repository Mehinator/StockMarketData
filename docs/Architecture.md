# معماری اولیه

```text
External Market Data API
          |
          v
StockMarketData.Infrastructure
  - MarketDataClient
  - SQL Server / EF Core
          |
          v
StockMarketData.Application
  - IngestionService
  - Quota orchestration
          |
          v
Ingestion Schema
  - t_SyncRun
  - t_ApiDailyUsage
  - t_SymbolSnapshot: یک JSON کامل در هر روز
  - t_IndicatorSnapshot: یک JSON کامل در هر روز
  - t_ApiResponse: پاسخ خام API تاریخچه نمادها
  - t_SymbolHistory: آماده مرحله Parse تاریخچه
          |
          v
Market Schema (future normalized data)
          |
          v
Analytics Schema (future calculations)
```

## تصمیم ذخیره‌سازی روزانه

API اول و سوم به ردیف‌های جداگانه هر نماد تبدیل نمی‌شوند. پاسخ کامل هر API، همراه با تاریخ میلادی و شمسی، یک‌بار در روز ذخیره می‌شود.

وجود Unique Constraint روی تاریخ باعث می‌شود در هر جدول فقط یک رکورد برای هر روز وجود داشته باشد. اجرای مجدد در همان روز، JSON همان رکورد را به‌روزرسانی می‌کند.

## اصل جداسازی

داده دریافتی در `Ingestion` نگه داشته می‌شود. مدل استاندارد و قابل ارائه برنامه در آینده داخل `Market` ساخته خواهد شد. محاسبات خود برنامه مانند اندیکاتورها، امتیازها، سیگنال‌ها و Backtestها در `Analytics` قرار می‌گیرند.
