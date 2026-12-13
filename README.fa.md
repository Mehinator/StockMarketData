# StockMarketData - Queue + Admin UI

این نسخه شامل موتور دریافت داده، صف تاریخچه نمادها و پنل مدیریتی وب است.

## امکانات

- دریافت JSON روزانه اطلاعات نمادها و اندیکاتورها
- استخراج `name`، `instance_code` و `full_name` از Snapshot نمادها
- درج و به‌روزرسانی صف `Ingestion.t_SymbolHistoryQueue`
- دریافت مرحله‌ای تاریخچه نمادها براساس سهمیه واقعی روز
- سقف روزانه تاریخچه: `440` درخواست
- ذخیره ایمنی: `20` درخواست
- Retry خطاها تا 3 بار
- ادامه پردازش نمادهای باقی‌مانده در روزهای بعد
- پنل وب فارسی و RTL
- زمان‌بندی روزانه ساعت 15:10 به وقت ایران
- دسترسی پنل فقط از localhost

## دیتابیس موجود

اگر جدول صف را قبلاً مطابق مراحل گفتگو ساخته‌اید، اسکریپت جدیدی لازم نیست.
برای دیتابیس تازه یا کنترل ساختار، فایل زیر را اجرا کنید:

```text
database/003_CreateOrUpdateSymbolHistoryQueue.sql
```

## جایگزینی پروژه

1. Visual Studio را ببندید.
2. از پوشه فعلی نسخه پشتیبان بگیرید.
3. این پروژه را در مسیر زیر قرار دهید:

```text
E:\04-Repos\StockMarketData
```

4. فایل `StockMarketData.sln` را باز کنید.
5. پروژه `StockMarketData.Api` را Startup Project قرار دهید.
6. `Rebuild Solution` را اجرا کنید.
7. با `Ctrl + F5` اجرا کنید.

مرورگر باید پنل را در یکی از آدرس‌های زیر باز کند:

```text
https://localhost:7243/admin
http://localhost:5184/admin
```

## توکن

پروژه Api و Worker از یک `UserSecretsId` مشترک استفاده می‌کنند. توکنی که قبلاً برای Worker ثبت شده، برای پنل نیز قابل استفاده است.

برای کنترل:

```powershell
dotnet user-secrets list --project .\src\StockMarketData.Api\StockMarketData.Api.csproj
```

## اولین اجرای عملیاتی

در داشبورد روی دکمه زیر بزنید:

```text
اجرای Pipeline روزانه
```

Pipeline این مراحل را اجرا می‌کند:

1. دریافت اطلاعات همه نمادهای بورس و فرابورس
2. ذخیره JSON روزانه در `t_SymbolSnapshot`
3. ساخت یا به‌روزرسانی صف نمادها
4. دریافت اندیکاتورها، اگر ساعت ایران 15 یا بیشتر باشد
5. محاسبه سهمیه باقی‌مانده
6. کنار گذاشتن 20 درخواست برای ذخیره ایمنی
7. دریافت تاریخچه نمادهای Pending تا سقف ظرفیت مجاز

## زمان‌بندی خودکار

تنظیمات در `src/StockMarketData.Api/appsettings.json`:

```json
"DailyScheduler": {
  "Enabled": true,
  "IranHour": 15,
  "IranMinute": 10,
  "RunOnStartupAfterScheduledTime": false
}
```

تا زمانی که پروژه Api در حال اجرا باشد، Pipeline هر روز ساعت 15:10 به وقت ایران اجرا می‌شود.
اگر برنامه در آن ساعت بسته باشد، از داشبورد به‌صورت دستی اجرا کنید. برای اجرای دائم، در مرحله بعد Api را به Windows Service یا IIS منتقل می‌کنیم.

## نکات مهم

- پروژه Worker به‌صورت پیش‌فرض غیرفعال است؛ عملیات روزمره را از پنل انجام دهید.
- پاسخ تاریخچه فعلاً به‌صورت JSON خام در `Ingestion.t_ApiResponse` ذخیره می‌شود.
- جدول `Ingestion.t_SymbolHistory` در مرحله بعد برای تبدیل JSON به کندل‌های روزانه استفاده خواهد شد.
- پنل فعلی احراز هویت کاربری ندارد و عمداً فقط از localhost باز می‌شود.

## Parse تاریخچه خام

نسخه Parse تاریخچه، پاسخ‌های موفق `ApiType=SymbolHistory` را بدون مصرف درخواست جدید می‌خواند، هر عضو آرایه JSON را در `Ingestion.t_SymbolHistory` Upsert می‌کند و سپس `IsParsed=1` قرار می‌دهد. قبل از اجرای نسخه جدید روی دیتابیس موجود، اسکریپت زیر اجرا شود:

```text
database/004_AddHistoryParsingIndexes.sql
```

در محیط تست مقدار `QueueProcessing:DailyHistoryLimit` در پروژه API روی `3` نگه داشته شده است.
