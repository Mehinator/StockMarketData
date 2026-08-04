USE [StockMarketData];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF SCHEMA_ID(N'Ingestion') IS NULL
BEGIN
    THROW 50001, N'Schema Ingestion وجود ندارد.', 1;
END;
GO

IF OBJECT_ID(N'Ingestion.t_SymbolHistoryQueue', N'U') IS NULL
BEGIN
    CREATE TABLE Ingestion.t_SymbolHistoryQueue
    (
        SymbolHistoryQueueId BIGINT IDENTITY(1,1) NOT NULL,
        SymbolName NVARCHAR(100) NOT NULL,
        QueueStatus TINYINT NOT NULL
            CONSTRAINT DF_SymbolHistoryQueue_QueueStatus DEFAULT (0),
        Priority INT NOT NULL
            CONSTRAINT DF_SymbolHistoryQueue_Priority DEFAULT (0),
        HistoryDays SMALLINT NOT NULL
            CONSTRAINT DF_SymbolHistoryQueue_HistoryDays DEFAULT (250),
        AttemptCount SMALLINT NOT NULL
            CONSTRAINT DF_SymbolHistoryQueue_AttemptCount DEFAULT (0),
        LastAttemptAtUtc DATETIMEOFFSET(7) NULL,
        NextAttemptAtUtc DATETIMEOFFSET(7) NULL,
        CompletedAtUtc DATETIMEOFFSET(7) NULL,
        LastHttpStatusCode INT NULL,
        LastApiResponseId BIGINT NULL,
        LastError NVARCHAR(2000) NULL,
        CreatedAtUtc DATETIMEOFFSET(7) NOT NULL
            CONSTRAINT DF_SymbolHistoryQueue_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc DATETIMEOFFSET(7) NOT NULL
            CONSTRAINT DF_SymbolHistoryQueue_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        RowVersion ROWVERSION NOT NULL,
        InstanceCode BIGINT NULL,
        FullName NVARCHAR(300) NULL,

        CONSTRAINT PK_SymbolHistoryQueue
            PRIMARY KEY CLUSTERED (SymbolHistoryQueueId),
        CONSTRAINT UQ_SymbolHistoryQueue_SymbolName
            UNIQUE (SymbolName),
        CONSTRAINT CK_SymbolHistoryQueue_QueueStatus
            CHECK (QueueStatus IN (0,1,2,3,4)),
        CONSTRAINT CK_SymbolHistoryQueue_HistoryDays
            CHECK (HistoryDays BETWEEN 1 AND 250),
        CONSTRAINT CK_SymbolHistoryQueue_AttemptCount
            CHECK (AttemptCount >= 0),
        CONSTRAINT FK_SymbolHistoryQueue_ApiResponse
            FOREIGN KEY (LastApiResponseId)
            REFERENCES Ingestion.t_ApiResponse(ApiResponseId)
    );
END;
GO

IF COL_LENGTH(N'Ingestion.t_SymbolHistoryQueue', N'InstanceCode') IS NULL
BEGIN
    EXEC sys.sp_executesql N'
        ALTER TABLE Ingestion.t_SymbolHistoryQueue
        ADD InstanceCode BIGINT NULL;
    ';
END;
GO

IF COL_LENGTH(N'Ingestion.t_SymbolHistoryQueue', N'FullName') IS NULL
BEGIN
    EXEC sys.sp_executesql N'
        ALTER TABLE Ingestion.t_SymbolHistoryQueue
        ADD FullName NVARCHAR(300) NULL;
    ';
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'Ingestion.t_SymbolHistoryQueue')
      AND name = N'IX_SymbolHistoryQueue_ReadyToProcess'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_SymbolHistoryQueue_ReadyToProcess
    ON Ingestion.t_SymbolHistoryQueue
    (
        QueueStatus,
        Priority DESC,
        NextAttemptAtUtc,
        SymbolHistoryQueueId
    )
    INCLUDE
    (
        SymbolName,
        HistoryDays,
        AttemptCount,
        InstanceCode,
        FullName
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'Ingestion.t_SymbolHistoryQueue')
      AND name = N'UX_SymbolHistoryQueue_InstanceCode'
)
BEGIN
    EXEC sys.sp_executesql N'
        CREATE UNIQUE NONCLUSTERED INDEX UX_SymbolHistoryQueue_InstanceCode
        ON Ingestion.t_SymbolHistoryQueue(InstanceCode)
        WHERE InstanceCode IS NOT NULL;
    ';
END;
GO

SELECT
     s.name AS SchemaName
    ,t.name AS TableName
    ,c.column_id AS ColumnOrder
    ,c.name AS ColumnName
    ,TYPE_NAME(c.user_type_id) AS DataType
    ,c.is_nullable AS IsNullable
FROM sys.tables AS t
INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
INNER JOIN sys.columns AS c ON c.object_id = t.object_id
WHERE s.name = N'Ingestion'
  AND t.name = N't_SymbolHistoryQueue'
ORDER BY c.column_id;
GO
