# معماری نسخه Queue + Admin

```text
Admin UI (Razor Pages)
        |
        v
In-memory command queue
        |
        v
Ingestion orchestration
        |
        +--> Symbols snapshot --> Queue seeder
        +--> Indicators snapshot
        +--> History queue processor
                         |
                         v
                 External Market API
                         |
                         v
                    SQL Server
```

## لایه‌ها

- `Domain`: Entityها و Enumهای پایدار
- `Application`: منطق دریافت، ساخت صف، پردازش صف و مدل‌های داشبورد
- `Infrastructure`: EF Core، SQL Server و HttpClient
- `Api`: پنل مدیریتی، فرمان‌های پس‌زمینه و زمان‌بندی روزانه
- `Worker`: اجرای بدون UI برای استقرارهای آینده

## کنترل سهمیه

```text
حد واقعی: 500
حد داخلی: 480
ذخیره ایمنی: 20
حد تاریخچه: 440
```

قبل از شروع صف، مصرف واقعی همان روز از `t_ApiDailyUsage` خوانده می‌شود. تعداد قابل پردازش برابر کوچک‌ترین مقدار میان سقف تاریخچه و ظرفیت باقی‌مانده پس از ذخیره ایمنی است.
