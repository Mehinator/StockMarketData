USE [StockMarketData];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

/* ============================================================
   PREVIEW / VALIDATION (READ-ONLY)
   ============================================================ */
SELECT
    DB_NAME() AS DatabaseName,
    SCHEMA_ID(N'Ingestion') AS IngestionSchemaId,
    SCHEMA_ID(N'Market') AS MarketSchemaId,
    OBJECT_ID(N'Ingestion.t_ApiResponse', N'U') AS ApiResponseObjectId,
    OBJECT_ID(N'Ingestion.t_MarketDayQueue', N'U') AS MarketDayQueueObjectId,
    OBJECT_ID(N'Market.t_DailySymbolMarketData', N'U') AS DailySymbolMarketDataObjectId;
GO

/* ============================================================
   APPROVED CHANGE: CREATE ONLY
   - Ingestion.t_MarketDayQueue
   - Market.t_DailySymbolMarketData
   No DROP / DELETE / UPDATE / ALTER of existing objects.
   ============================================================ */
BEGIN TRY
    BEGIN TRANSACTION;

    IF DB_NAME() <> N'StockMarketData'
        THROW 51000, N'اسکریپت باید روی دیتابیس StockMarketData اجرا شود.', 1;

    IF SCHEMA_ID(N'Ingestion') IS NULL
        THROW 51001, N'Schema با نام Ingestion وجود ندارد.', 1;

    IF SCHEMA_ID(N'Market') IS NULL
        THROW 51002, N'Schema با نام Market وجود ندارد.', 1;

    IF OBJECT_ID(N'Ingestion.t_ApiResponse', N'U') IS NULL
        THROW 51003, N'جدول Ingestion.t_ApiResponse وجود ندارد؛ ابتدا Bootstrap پایه را اجرا کنید.', 1;

    IF OBJECT_ID(N'Ingestion.t_MarketDayQueue', N'U') IS NULL
    BEGIN
        CREATE TABLE [Ingestion].[t_MarketDayQueue]
        (
            [MarketDayQueueId] BIGINT IDENTITY(1,1) NOT NULL,
            [MarketDate] DATE NOT NULL,
            [MarketDateFa] NVARCHAR(10) NOT NULL,
            [QueueStatus] TINYINT NOT NULL
                CONSTRAINT [DF_t_MarketDayQueue_QueueStatus] DEFAULT (0),
            [AttemptCount] SMALLINT NOT NULL
                CONSTRAINT [DF_t_MarketDayQueue_AttemptCount] DEFAULT (0),
            [LastAttemptAtUtc] DATETIMEOFFSET(7) NULL,
            [NextAttemptAtUtc] DATETIMEOFFSET(7) NULL,
            [CompletedAtUtc] DATETIMEOFFSET(7) NULL,
            [LastHttpStatusCode] INT NULL,
            [LastApiResponseId] BIGINT NULL,
            [ReceivedRowCount] INT NOT NULL
                CONSTRAINT [DF_t_MarketDayQueue_ReceivedRowCount] DEFAULT (0),
            [InsertedRowCount] INT NOT NULL
                CONSTRAINT [DF_t_MarketDayQueue_InsertedRowCount] DEFAULT (0),
            [UpdatedRowCount] INT NOT NULL
                CONSTRAINT [DF_t_MarketDayQueue_UpdatedRowCount] DEFAULT (0),
            [SkippedRowCount] INT NOT NULL
                CONSTRAINT [DF_t_MarketDayQueue_SkippedRowCount] DEFAULT (0),
            [LastError] NVARCHAR(2000) NULL,
            [CreatedAtUtc] DATETIMEOFFSET(7) NOT NULL
                CONSTRAINT [DF_t_MarketDayQueue_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
            [UpdatedAtUtc] DATETIMEOFFSET(7) NOT NULL
                CONSTRAINT [DF_t_MarketDayQueue_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
            [RowVersion] ROWVERSION NOT NULL,

            CONSTRAINT [PK_t_MarketDayQueue]
                PRIMARY KEY CLUSTERED ([MarketDayQueueId]),

            CONSTRAINT [UQ_t_MarketDayQueue_MarketDate]
                UNIQUE ([MarketDate]),

            CONSTRAINT [UQ_t_MarketDayQueue_MarketDateFa]
                UNIQUE ([MarketDateFa]),

            CONSTRAINT [CK_t_MarketDayQueue_QueueStatus]
                CHECK ([QueueStatus] IN (0,1,2,3,4,5)),

            CONSTRAINT [CK_t_MarketDayQueue_AttemptCount]
                CHECK ([AttemptCount] >= 0),

            CONSTRAINT [CK_t_MarketDayQueue_RowCounts]
                CHECK
                (
                    [ReceivedRowCount] >= 0
                    AND [InsertedRowCount] >= 0
                    AND [UpdatedRowCount] >= 0
                    AND [SkippedRowCount] >= 0
                ),

            CONSTRAINT [FK_t_MarketDayQueue_t_ApiResponse]
                FOREIGN KEY ([LastApiResponseId])
                REFERENCES [Ingestion].[t_ApiResponse] ([ApiResponseId])
        );

        CREATE NONCLUSTERED INDEX [IX_t_MarketDayQueue_ReadyToProcess]
            ON [Ingestion].[t_MarketDayQueue]
            (
                [QueueStatus],
                [NextAttemptAtUtc],
                [MarketDate],
                [MarketDayQueueId]
            )
            INCLUDE
            (
                [AttemptCount],
                [LastApiResponseId]
            );

        CREATE NONCLUSTERED INDEX [IX_t_MarketDayQueue_CompletedAtUtc]
            ON [Ingestion].[t_MarketDayQueue]
            ([CompletedAtUtc], [MarketDate]);
    END;

    IF OBJECT_ID(N'Market.t_DailySymbolMarketData', N'U') IS NULL
    BEGIN
        CREATE TABLE [Market].[t_DailySymbolMarketData]
        (
            [DailySymbolMarketDataId] BIGINT IDENTITY(1,1) NOT NULL,
            [MarketDate] DATE NOT NULL,
            [MarketDateFa] NVARCHAR(10) NOT NULL,
            [ApiResponseId] BIGINT NOT NULL,
            [SourceRowNumber] INT NOT NULL,

            [InstrumentCode] BIGINT NOT NULL,
            [SymbolName] NVARCHAR(100) NOT NULL,
            [NamadCode] NVARCHAR(32) NULL,
            [CompanyCode] NVARCHAR(32) NULL,
            [IndustryCode] NVARCHAR(16) NULL,
            [SubIndustryCode] NVARCHAR(16) NULL,
            [FullName] NVARCHAR(300) NULL,
            [LatinName] NVARCHAR(300) NULL,
            [TypeName] NVARCHAR(200) NULL,
            [SubTypeName] NVARCHAR(200) NULL,
            [MarketName] NVARCHAR(200) NULL,
            [StateName] NVARCHAR(50) NULL,
            [LastUpdateTime] INT NULL,
            [SourceLastTradeDate] INT NULL,

            [YesterdayPrice] BIGINT NULL,
            [FirstPrice] BIGINT NULL,
            [LowPrice] BIGINT NULL,
            [HighPrice] BIGINT NULL,
            [ClosePrice] BIGINT NULL,
            [ClosePriceChange] BIGINT NULL,
            [ClosePriceChangePercent] DECIMAL(19,6) NULL,
            [FinalPrice] BIGINT NULL,
            [FinalPriceChange] BIGINT NULL,
            [FinalPriceChangePercent] DECIMAL(19,6) NULL,

            [Eps] BIGINT NULL,
            [PeRatio] DECIMAL(19,6) NULL,
            [FreeFloatPercent] DECIMAL(19,6) NULL,
            [BasisVolume] BIGINT NULL,
            [AllStocks] BIGINT NULL,

            [TradeVolume] BIGINT NULL,
            [TradeValue] BIGINT NULL,
            [TradeNumber] BIGINT NULL,
            [MarketValue] BIGINT NULL,

            [RealBuyCount] BIGINT NULL,
            [CorporateBuyCount] BIGINT NULL,
            [RealSellCount] BIGINT NULL,
            [CorporateSellCount] BIGINT NULL,
            [RealBuyVolume] BIGINT NULL,
            [CorporateBuyVolume] BIGINT NULL,
            [RealSellVolume] BIGINT NULL,
            [CorporateSellVolume] BIGINT NULL,
            [RealBuyValue] BIGINT NULL,
            [CorporateBuyValue] BIGINT NULL,
            [RealSellValue] BIGINT NULL,
            [CorporateSellValue] BIGINT NULL,

            [RecordJson] NVARCHAR(MAX) NOT NULL,
            [ReceivedAtUtc] DATETIMEOFFSET(7) NOT NULL,
            [CreatedAtUtc] DATETIMEOFFSET(7) NOT NULL
                CONSTRAINT [DF_t_DailySymbolMarketData_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),

            CONSTRAINT [PK_t_DailySymbolMarketData]
                PRIMARY KEY CLUSTERED ([DailySymbolMarketDataId]),

            CONSTRAINT [FK_t_DailySymbolMarketData_t_ApiResponse]
                FOREIGN KEY ([ApiResponseId])
                REFERENCES [Ingestion].[t_ApiResponse] ([ApiResponseId]),

            CONSTRAINT [CK_t_DailySymbolMarketData_SourceRowNumber]
                CHECK ([SourceRowNumber] > 0),

            CONSTRAINT [CK_t_DailySymbolMarketData_RecordJson_IsJson]
                CHECK (ISJSON([RecordJson]) = 1)
        );

        CREATE UNIQUE NONCLUSTERED INDEX [UX_t_DailySymbolMarketData_MarketDate_InstrumentCode]
            ON [Market].[t_DailySymbolMarketData]
            ([MarketDate], [InstrumentCode]);

        CREATE UNIQUE NONCLUSTERED INDEX [UX_t_DailySymbolMarketData_ApiResponseId_SourceRowNumber]
            ON [Market].[t_DailySymbolMarketData]
            ([ApiResponseId], [SourceRowNumber]);

        CREATE NONCLUSTERED INDEX [IX_t_DailySymbolMarketData_InstrumentCode_MarketDate]
            ON [Market].[t_DailySymbolMarketData]
            ([InstrumentCode], [MarketDate])
            INCLUDE
            (
                [SymbolName],
                [LowPrice],
                [HighPrice],
                [ClosePrice],
                [FinalPrice],
                [TradeVolume]
            );

        CREATE NONCLUSTERED INDEX [IX_t_DailySymbolMarketData_MarketDate_SymbolName]
            ON [Market].[t_DailySymbolMarketData]
            ([MarketDate], [SymbolName])
            INCLUDE
            (
                [InstrumentCode],
                [ClosePrice],
                [FinalPrice],
                [TradeVolume],
                [TradeValue]
            );
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

/* ============================================================
   POST-VALIDATION (READ-ONLY)
   ============================================================ */
SELECT
    s.name AS SchemaName,
    t.name AS TableName,
    SUM(p.rows) AS [RowCount]
FROM sys.tables AS t
INNER JOIN sys.schemas AS s
    ON s.schema_id = t.schema_id
LEFT JOIN sys.partitions AS p
    ON p.object_id = t.object_id
   AND p.index_id IN (0,1)
WHERE
    (s.name = N'Ingestion' AND t.name = N't_MarketDayQueue')
    OR
    (s.name = N'Market' AND t.name = N't_DailySymbolMarketData')
GROUP BY
    s.name,
    t.name
ORDER BY
    s.name,
    t.name;

SELECT
    s.name AS SchemaName,
    t.name AS TableName,
    i.name AS IndexName,
    i.is_unique,
    i.type_desc
FROM sys.indexes AS i
INNER JOIN sys.tables AS t
    ON t.object_id = i.object_id
INNER JOIN sys.schemas AS s
    ON s.schema_id = t.schema_id
WHERE
    i.index_id > 0
    AND
    (
        (s.name = N'Ingestion' AND t.name = N't_MarketDayQueue')
        OR
        (s.name = N'Market' AND t.name = N't_DailySymbolMarketData')
    )
ORDER BY
    s.name,
    t.name,
    i.index_id;
GO
