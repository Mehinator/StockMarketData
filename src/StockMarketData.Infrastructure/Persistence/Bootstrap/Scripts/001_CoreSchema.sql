SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF SCHEMA_ID(N'Ingestion') IS NULL EXEC(N'CREATE SCHEMA [Ingestion]');
    IF SCHEMA_ID(N'Market') IS NULL EXEC(N'CREATE SCHEMA [Market]');
    IF SCHEMA_ID(N'Analytics') IS NULL EXEC(N'CREATE SCHEMA [Analytics]');

    IF OBJECT_ID(N'[Ingestion].[t_SyncRun]', N'U') IS NULL
    BEGIN
        CREATE TABLE [Ingestion].[t_SyncRun]
        (
            [SyncRunId] BIGINT IDENTITY(1,1) NOT NULL,
            [SyncType] TINYINT NOT NULL,
            [Status] TINYINT NOT NULL,
            [StartedAtUtc] DATETIMEOFFSET(7) NOT NULL,
            [FinishedAtUtc] DATETIMEOFFSET(7) NULL,
            [RequestCount] INT NOT NULL CONSTRAINT [DF_t_SyncRun_RequestCount] DEFAULT (0),
            [ReceivedRowCount] INT NOT NULL CONSTRAINT [DF_t_SyncRun_ReceivedRowCount] DEFAULT (0),
            [InsertedRowCount] INT NOT NULL CONSTRAINT [DF_t_SyncRun_InsertedRowCount] DEFAULT (0),
            [UpdatedRowCount] INT NOT NULL CONSTRAINT [DF_t_SyncRun_UpdatedRowCount] DEFAULT (0),
            [SkippedRowCount] INT NOT NULL CONSTRAINT [DF_t_SyncRun_SkippedRowCount] DEFAULT (0),
            [FailedRowCount] INT NOT NULL CONSTRAINT [DF_t_SyncRun_FailedRowCount] DEFAULT (0),
            [ErrorMessage] NVARCHAR(4000) NULL,
            [CreatedAtUtc] DATETIMEOFFSET(7) NOT NULL CONSTRAINT [DF_t_SyncRun_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
            CONSTRAINT [PK_t_SyncRun] PRIMARY KEY CLUSTERED ([SyncRunId])
        );

        CREATE INDEX [IX_t_SyncRun_SyncType_StartedAtUtc]
            ON [Ingestion].[t_SyncRun] ([SyncType], [StartedAtUtc]);
    END;

    IF OBJECT_ID(N'[Ingestion].[t_ApiResponse]', N'U') IS NULL
    BEGIN
        CREATE TABLE [Ingestion].[t_ApiResponse]
        (
            [ApiResponseId] BIGINT IDENTITY(1,1) NOT NULL,
            [SyncRunId] BIGINT NOT NULL,
            [ApiType] TINYINT NOT NULL,
            [RequestKey] NVARCHAR(300) NULL,
            [RequestParameters] NVARCHAR(1000) NULL,
            [RequestedAtUtc] DATETIMEOFFSET(7) NOT NULL,
            [ResponseReceivedAtUtc] DATETIMEOFFSET(7) NOT NULL,
            [HttpStatusCode] INT NULL,
            [ResponseHash] VARCHAR(64) NULL,
            [ResponseBody] NVARCHAR(MAX) NULL,
            [IsParsed] BIT NOT NULL CONSTRAINT [DF_t_ApiResponse_IsParsed] DEFAULT (0),
            [ParseError] NVARCHAR(4000) NULL,
            [CreatedAtUtc] DATETIMEOFFSET(7) NOT NULL CONSTRAINT [DF_t_ApiResponse_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
            CONSTRAINT [PK_t_ApiResponse] PRIMARY KEY CLUSTERED ([ApiResponseId]),
            CONSTRAINT [FK_t_ApiResponse_t_SyncRun] FOREIGN KEY ([SyncRunId])
                REFERENCES [Ingestion].[t_SyncRun] ([SyncRunId])
        );

        CREATE INDEX [IX_t_ApiResponse_ApiType_IsParsed_ApiResponseId]
            ON [Ingestion].[t_ApiResponse] ([ApiType], [IsParsed], [ApiResponseId])
            INCLUDE ([HttpStatusCode], [RequestKey]);
        CREATE INDEX [IX_t_ApiResponse_ApiType_ResponseReceivedAtUtc]
            ON [Ingestion].[t_ApiResponse] ([ApiType], [ResponseReceivedAtUtc]);
        CREATE INDEX [IX_t_ApiResponse_ResponseHash]
            ON [Ingestion].[t_ApiResponse] ([ResponseHash]);
    END;

    IF OBJECT_ID(N'[Ingestion].[t_ApiDailyUsage]', N'U') IS NULL
    BEGIN
        CREATE TABLE [Ingestion].[t_ApiDailyUsage]
        (
            [ApiDailyUsageId] BIGINT IDENTITY(1,1) NOT NULL,
            [UsageDate] DATE NOT NULL,
            [MaximumRequestCount] INT NOT NULL,
            [InternalRequestLimit] INT NOT NULL,
            [ReservedRequestCount] INT NOT NULL CONSTRAINT [DF_t_ApiDailyUsage_ReservedRequestCount] DEFAULT (0),
            [UsedRequestCount] INT NOT NULL CONSTRAINT [DF_t_ApiDailyUsage_UsedRequestCount] DEFAULT (0),
            [FailedRequestCount] INT NOT NULL CONSTRAINT [DF_t_ApiDailyUsage_FailedRequestCount] DEFAULT (0),
            [CreatedAtUtc] DATETIMEOFFSET(7) NOT NULL CONSTRAINT [DF_t_ApiDailyUsage_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
            [UpdatedAtUtc] DATETIMEOFFSET(7) NOT NULL CONSTRAINT [DF_t_ApiDailyUsage_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
            [RowVersion] ROWVERSION NOT NULL,
            CONSTRAINT [PK_t_ApiDailyUsage] PRIMARY KEY CLUSTERED ([ApiDailyUsageId]),
            CONSTRAINT [UQ_t_ApiDailyUsage_UsageDate] UNIQUE ([UsageDate]),
            CONSTRAINT [CK_t_ApiDailyUsage_Counts] CHECK
            (
                [MaximumRequestCount] > 0
                AND [InternalRequestLimit] > 0
                AND [InternalRequestLimit] <= [MaximumRequestCount]
                AND [ReservedRequestCount] >= 0
                AND [UsedRequestCount] >= 0
                AND [FailedRequestCount] >= 0
            )
        );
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
            CONSTRAINT [CK_t_SymbolSnapshot_ResponseJson_IsJson] CHECK (ISJSON([ResponseJson]) = 1)
        );
    END;

    IF OBJECT_ID(N'[Ingestion].[t_SymbolHistory]', N'U') IS NULL
    BEGIN
        CREATE TABLE [Ingestion].[t_SymbolHistory]
        (
            [SymbolHistoryId] BIGINT IDENTITY(1,1) NOT NULL,
            [SyncRunId] BIGINT NOT NULL,
            [ApiResponseId] BIGINT NOT NULL,
            [SourceRowNumber] INT NOT NULL,
            [InstrumentCode] NVARCHAR(100) NULL,
            [SymbolName] NVARCHAR(200) NOT NULL,
            [TradeDate] DATE NULL,
            [TradeDateFa] NVARCHAR(20) NULL,
            [RecordJson] NVARCHAR(MAX) NOT NULL,
            [ReceivedAtUtc] DATETIMEOFFSET(7) NOT NULL,
            [CreatedAtUtc] DATETIMEOFFSET(7) NOT NULL CONSTRAINT [DF_t_SymbolHistory_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
            CONSTRAINT [PK_t_SymbolHistory] PRIMARY KEY CLUSTERED ([SymbolHistoryId]),
            CONSTRAINT [FK_t_SymbolHistory_t_SyncRun] FOREIGN KEY ([SyncRunId])
                REFERENCES [Ingestion].[t_SyncRun] ([SyncRunId]),
            CONSTRAINT [FK_t_SymbolHistory_t_ApiResponse] FOREIGN KEY ([ApiResponseId])
                REFERENCES [Ingestion].[t_ApiResponse] ([ApiResponseId]),
            CONSTRAINT [CK_t_SymbolHistory_RecordJson_IsJson] CHECK (ISJSON([RecordJson]) = 1)
        );

        CREATE UNIQUE INDEX [UX_t_SymbolHistory_ApiResponseId_SourceRowNumber]
            ON [Ingestion].[t_SymbolHistory] ([ApiResponseId], [SourceRowNumber]);
        CREATE UNIQUE INDEX [UX_t_SymbolHistory_InstrumentCode_TradeDateFa]
            ON [Ingestion].[t_SymbolHistory] ([InstrumentCode], [TradeDateFa])
            WHERE [InstrumentCode] IS NOT NULL AND [TradeDateFa] IS NOT NULL;
        CREATE INDEX [IX_t_SymbolHistory_InstrumentCode_TradeDate]
            ON [Ingestion].[t_SymbolHistory] ([InstrumentCode], [TradeDate]);
        CREATE INDEX [IX_t_SymbolHistory_SymbolName_TradeDate]
            ON [Ingestion].[t_SymbolHistory] ([SymbolName], [TradeDate]);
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
            CONSTRAINT [CK_t_IndicatorSnapshot_ResponseJson_IsJson] CHECK (ISJSON([ResponseJson]) = 1)
        );
    END;


    IF OBJECT_ID(N'[Ingestion].[t_SymbolHistoryQueue]', N'U') IS NULL
    BEGIN
        CREATE TABLE [Ingestion].[t_SymbolHistoryQueue]
        (
            [SymbolHistoryQueueId] BIGINT IDENTITY(1,1) NOT NULL,
            [SymbolName] NVARCHAR(100) NOT NULL,
            [QueueStatus] TINYINT NOT NULL CONSTRAINT [DF_SymbolHistoryQueue_QueueStatus] DEFAULT (0),
            [Priority] INT NOT NULL CONSTRAINT [DF_SymbolHistoryQueue_Priority] DEFAULT (0),
            [HistoryDays] SMALLINT NOT NULL CONSTRAINT [DF_SymbolHistoryQueue_HistoryDays] DEFAULT (250),
            [AttemptCount] SMALLINT NOT NULL CONSTRAINT [DF_SymbolHistoryQueue_AttemptCount] DEFAULT (0),
            [LastAttemptAtUtc] DATETIMEOFFSET(7) NULL,
            [NextAttemptAtUtc] DATETIMEOFFSET(7) NULL,
            [CompletedAtUtc] DATETIMEOFFSET(7) NULL,
            [LastHttpStatusCode] INT NULL,
            [LastApiResponseId] BIGINT NULL,
            [LastError] NVARCHAR(2000) NULL,
            [CreatedAtUtc] DATETIMEOFFSET(7) NOT NULL CONSTRAINT [DF_SymbolHistoryQueue_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
            [UpdatedAtUtc] DATETIMEOFFSET(7) NOT NULL CONSTRAINT [DF_SymbolHistoryQueue_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
            [RowVersion] ROWVERSION NOT NULL,
            [InstanceCode] BIGINT NULL,
            [FullName] NVARCHAR(300) NULL,
            CONSTRAINT [PK_SymbolHistoryQueue] PRIMARY KEY CLUSTERED ([SymbolHistoryQueueId]),
            CONSTRAINT [UQ_SymbolHistoryQueue_SymbolName] UNIQUE ([SymbolName]),
            CONSTRAINT [CK_SymbolHistoryQueue_QueueStatus] CHECK ([QueueStatus] IN (0,1,2,3,4)),
            CONSTRAINT [CK_SymbolHistoryQueue_HistoryDays] CHECK ([HistoryDays] BETWEEN 1 AND 250),
            CONSTRAINT [CK_SymbolHistoryQueue_AttemptCount] CHECK ([AttemptCount] >= 0),
            CONSTRAINT [FK_SymbolHistoryQueue_ApiResponse] FOREIGN KEY ([LastApiResponseId])
                REFERENCES [Ingestion].[t_ApiResponse] ([ApiResponseId])
        );

        CREATE NONCLUSTERED INDEX [IX_SymbolHistoryQueue_ReadyToProcess]
            ON [Ingestion].[t_SymbolHistoryQueue]
            ([QueueStatus], [Priority] DESC, [NextAttemptAtUtc], [SymbolHistoryQueueId])
            INCLUDE ([SymbolName], [HistoryDays], [AttemptCount], [InstanceCode], [FullName]);

        CREATE UNIQUE NONCLUSTERED INDEX [UX_SymbolHistoryQueue_InstanceCode]
            ON [Ingestion].[t_SymbolHistoryQueue] ([InstanceCode])
            WHERE [InstanceCode] IS NOT NULL;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
