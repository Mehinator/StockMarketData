USE [StockMarketData];
GO

SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'Ingestion.t_SymbolHistory', N'U') IS NULL
BEGIN
    THROW 50001, N'جدول Ingestion.t_SymbolHistory وجود ندارد.', 1;
END;
GO

IF EXISTS
(
    SELECT 1
    FROM Ingestion.t_SymbolHistory
    WHERE InstrumentCode IS NOT NULL
      AND TradeDateFa IS NOT NULL
    GROUP BY InstrumentCode, TradeDateFa
    HAVING COUNT(*) > 1
)
BEGIN
    THROW 50002, N'در t_SymbolHistory برای InstrumentCode و TradeDateFa رکورد تکراری وجود دارد. ابتدا Duplicateها را بررسی کنید.', 1;
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'Ingestion.t_SymbolHistory')
      AND name = N'UX_t_SymbolHistory_InstrumentCode_TradeDateFa'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX
        UX_t_SymbolHistory_InstrumentCode_TradeDateFa
    ON Ingestion.t_SymbolHistory
    (
        InstrumentCode,
        TradeDateFa
    )
    WHERE InstrumentCode IS NOT NULL
      AND TradeDateFa IS NOT NULL;
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'Ingestion.t_ApiResponse')
      AND name = N'IX_t_ApiResponse_ApiType_IsParsed_ApiResponseId'
)
BEGIN
    CREATE NONCLUSTERED INDEX
        IX_t_ApiResponse_ApiType_IsParsed_ApiResponseId
    ON Ingestion.t_ApiResponse
    (
        ApiType,
        IsParsed,
        ApiResponseId
    )
    INCLUDE
    (
        HttpStatusCode,
        RequestKey
    );
END;
GO
