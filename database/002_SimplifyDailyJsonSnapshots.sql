SET NOCOUNT ON;
SET XACT_ABORT ON;

/*
    این اسکریپت فقط برای ارتقای دیتابیسی است که نسخه قدیمی فایل 001 قبلاً روی آن اجرا شده است.
    برای دیتابیس تازه، این فایل را اجرا نکنید و مستقیماً 001_CreateInitialSchema.sql را اجرا کنید.
*/

IF SCHEMA_ID(N'Ingestion') IS NULL
BEGIN
    THROW 51000, N'Schema با نام Ingestion وجود ندارد. ابتدا فایل 001_CreateInitialSchema.sql را روی دیتابیس صحیح اجرا کنید.', 1;
END;

IF OBJECT_ID(N'[Ingestion].[t_SyncRun]', N'U') IS NULL
BEGIN
    THROW 51001, N'ساختار اولیه دیتابیس کامل نیست. ابتدا فایل 001_CreateInitialSchema.sql را اجرا کنید.', 1;
END;

SELECT
     QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) AS TableName
    ,SUM(p.rows) AS [ExistingRowCount]
FROM sys.tables AS t
INNER JOIN sys.schemas AS s
    ON s.schema_id = t.schema_id
INNER JOIN sys.partitions AS p
    ON p.object_id = t.object_id
   AND p.index_id IN (0, 1)
WHERE s.name = N'Ingestion'
  AND t.name IN (N't_SymbolSnapshot', N't_IndicatorSnapshot')
GROUP BY s.name, t.name
ORDER BY t.name;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'[Ingestion].[t_SymbolSnapshot]', N'U') IS NOT NULL
       AND COL_LENGTH(N'Ingestion.t_SymbolSnapshot', N'SourceRowNumber') IS NOT NULL
    BEGIN
        IF EXISTS (SELECT 1 FROM [Ingestion].[t_SymbolSnapshot])
        BEGIN
            THROW 51002, N't_SymbolSnapshot دارای داده است. برای جلوگیری از حذف داده، اسکریپت متوقف شد.', 1;
        END;

        DROP TABLE [Ingestion].[t_SymbolSnapshot];
    END;

    IF OBJECT_ID(N'[Ingestion].[t_IndicatorSnapshot]', N'U') IS NOT NULL
       AND COL_LENGTH(N'Ingestion.t_IndicatorSnapshot', N'SourceRowNumber') IS NOT NULL
    BEGIN
        IF EXISTS (SELECT 1 FROM [Ingestion].[t_IndicatorSnapshot])
        BEGIN
            THROW 51003, N't_IndicatorSnapshot دارای داده است. برای جلوگیری از حذف داده، اسکریپت متوقف شد.', 1;
        END;

        DROP TABLE [Ingestion].[t_IndicatorSnapshot];
    END;

    IF OBJECT_ID(N'[Ingestion].[t_SymbolSnapshot]', N'U') IS NULL
    BEGIN
        CREATE TABLE [Ingestion].[t_SymbolSnapshot]
        (
            [SymbolSnapshotId] BIGINT IDENTITY(1,1) NOT NULL,
            [SnapshotDate] DATE NOT NULL,
            [SnapshotDateFa] NVARCHAR(10) NOT NULL,
            [ResponseJson] NVARCHAR(MAX) NOT NULL,
            CONSTRAINT [PK_t_SymbolSnapshot] PRIMARY KEY CLUSTERED ([SymbolSnapshotId]),
            CONSTRAINT [UQ_t_SymbolSnapshot_SnapshotDate] UNIQUE ([SnapshotDate]),
            CONSTRAINT [CK_t_SymbolSnapshot_ResponseJson_IsJson]
                CHECK (ISJSON([ResponseJson]) = 1)
        );
    END;

    IF OBJECT_ID(N'[Ingestion].[t_IndicatorSnapshot]', N'U') IS NULL
    BEGIN
        CREATE TABLE [Ingestion].[t_IndicatorSnapshot]
        (
            [IndicatorSnapshotId] BIGINT IDENTITY(1,1) NOT NULL,
            [IndicatorDate] DATE NOT NULL,
            [IndicatorDateFa] NVARCHAR(10) NOT NULL,
            [ResponseJson] NVARCHAR(MAX) NOT NULL,
            CONSTRAINT [PK_t_IndicatorSnapshot] PRIMARY KEY CLUSTERED ([IndicatorSnapshotId]),
            CONSTRAINT [UQ_t_IndicatorSnapshot_IndicatorDate] UNIQUE ([IndicatorDate]),
            CONSTRAINT [CK_t_IndicatorSnapshot_ResponseJson_IsJson]
                CHECK (ISJSON([ResponseJson]) = 1)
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

SELECT
     s.name AS SchemaName
    ,t.name AS TableName
    ,c.column_id AS ColumnOrder
    ,c.name AS ColumnName
    ,TYPE_NAME(c.user_type_id) AS DataType
    ,c.max_length AS MaxLength
    ,c.is_nullable AS IsNullable
FROM sys.tables AS t
INNER JOIN sys.schemas AS s
    ON s.schema_id = t.schema_id
INNER JOIN sys.columns AS c
    ON c.object_id = t.object_id
WHERE s.name = N'Ingestion'
  AND t.name IN (N't_SymbolSnapshot', N't_IndicatorSnapshot')
ORDER BY t.name, c.column_id;
