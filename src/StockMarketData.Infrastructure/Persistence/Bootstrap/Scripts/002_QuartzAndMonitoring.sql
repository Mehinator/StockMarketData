SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF SCHEMA_ID(N'Ingestion') IS NULL
    BEGIN
        EXEC(N'CREATE SCHEMA [Ingestion]');
    END;

    DECLARE @RequiredQuartzTables TABLE
    (
        TableName SYSNAME NOT NULL PRIMARY KEY
    );

    INSERT INTO @RequiredQuartzTables (TableName)
    VALUES
         (N'QRTZ_CALENDARS')
        ,(N'QRTZ_CRON_TRIGGERS')
        ,(N'QRTZ_FIRED_TRIGGERS')
        ,(N'QRTZ_PAUSED_TRIGGER_GRPS')
        ,(N'QRTZ_SCHEDULER_STATE')
        ,(N'QRTZ_LOCKS')
        ,(N'QRTZ_JOB_DETAILS')
        ,(N'QRTZ_SIMPLE_TRIGGERS')
        ,(N'QRTZ_SIMPROP_TRIGGERS')
        ,(N'QRTZ_BLOB_TRIGGERS')
        ,(N'QRTZ_TRIGGERS');

    DECLARE @ExistingQuartzTableCount INT;

    SELECT
        @ExistingQuartzTableCount = COUNT(*)
    FROM @RequiredQuartzTables AS r
    INNER JOIN sys.tables AS t
        ON t.name = r.TableName
    WHERE t.schema_id = SCHEMA_ID(N'dbo');

    IF @ExistingQuartzTableCount NOT IN (0, 11)
    BEGIN
        THROW 50004,
              N'Quartz schema is partially present. Automatic repair is intentionally disabled; inspect the QRTZ_* tables before continuing.',
              1;
    END;

    IF @ExistingQuartzTableCount = 0
    BEGIN
        CREATE TABLE dbo.QRTZ_CALENDARS
        (
            SCHED_NAME      NVARCHAR(120) NOT NULL,
            CALENDAR_NAME   NVARCHAR(200) NOT NULL,
            CALENDAR        VARBINARY(MAX) NOT NULL,

            CONSTRAINT PK_QRTZ_CALENDARS
                PRIMARY KEY CLUSTERED
                (
                    SCHED_NAME,
                    CALENDAR_NAME
                )
        );

        CREATE TABLE dbo.QRTZ_JOB_DETAILS
        (
            SCHED_NAME          NVARCHAR(120) NOT NULL,
            JOB_NAME            NVARCHAR(150) NOT NULL,
            JOB_GROUP           NVARCHAR(150) NOT NULL,
            DESCRIPTION         NVARCHAR(250) NULL,
            JOB_CLASS_NAME      NVARCHAR(250) NOT NULL,
            IS_DURABLE          BIT NOT NULL,
            IS_NONCONCURRENT    BIT NOT NULL,
            IS_UPDATE_DATA      BIT NOT NULL,
            REQUESTS_RECOVERY   BIT NOT NULL,
            JOB_DATA            VARBINARY(MAX) NULL,

            CONSTRAINT PK_QRTZ_JOB_DETAILS
                PRIMARY KEY CLUSTERED
                (
                    SCHED_NAME,
                    JOB_NAME,
                    JOB_GROUP
                )
        );

        CREATE TABLE dbo.QRTZ_TRIGGERS
        (
            SCHED_NAME              NVARCHAR(120) NOT NULL,
            TRIGGER_NAME            NVARCHAR(150) NOT NULL,
            TRIGGER_GROUP           NVARCHAR(150) NOT NULL,
            JOB_NAME                NVARCHAR(150) NOT NULL,
            JOB_GROUP               NVARCHAR(150) NOT NULL,
            DESCRIPTION             NVARCHAR(250) NULL,
            NEXT_FIRE_TIME          BIGINT NULL,
            PREV_FIRE_TIME          BIGINT NULL,
            PRIORITY                INT NULL,
            TRIGGER_STATE           NVARCHAR(16) NOT NULL,
            TRIGGER_TYPE            NVARCHAR(8) NOT NULL,
            START_TIME              BIGINT NOT NULL,
            END_TIME                BIGINT NULL,
            CALENDAR_NAME           NVARCHAR(200) NULL,
            MISFIRE_INSTR           INT NULL,
            MISFIRE_ORIG_FIRE_TIME  BIGINT NULL,
            EXECUTION_GROUP         NVARCHAR(200) NULL,
            PREFERRED_NODE          NVARCHAR(200) NULL,
            PREFERRED_NODE_AUTO     BIT NOT NULL
                CONSTRAINT DF_QRTZ_TRIGGERS_PREFERRED_NODE_AUTO
                DEFAULT (0),
            JOB_DATA                VARBINARY(MAX) NULL,

            CONSTRAINT PK_QRTZ_TRIGGERS
                PRIMARY KEY CLUSTERED
                (
                    SCHED_NAME,
                    TRIGGER_NAME,
                    TRIGGER_GROUP
                ),

            CONSTRAINT FK_QRTZ_TRIGGERS_QRTZ_JOB_DETAILS
                FOREIGN KEY
                (
                    SCHED_NAME,
                    JOB_NAME,
                    JOB_GROUP
                )
                REFERENCES dbo.QRTZ_JOB_DETAILS
                (
                    SCHED_NAME,
                    JOB_NAME,
                    JOB_GROUP
                )
        );

        CREATE TABLE dbo.QRTZ_CRON_TRIGGERS
        (
            SCHED_NAME       NVARCHAR(120) NOT NULL,
            TRIGGER_NAME     NVARCHAR(150) NOT NULL,
            TRIGGER_GROUP    NVARCHAR(150) NOT NULL,
            CRON_EXPRESSION  NVARCHAR(120) NOT NULL,
            TIME_ZONE_ID     NVARCHAR(80) NULL,

            CONSTRAINT PK_QRTZ_CRON_TRIGGERS
                PRIMARY KEY CLUSTERED
                (
                    SCHED_NAME,
                    TRIGGER_NAME,
                    TRIGGER_GROUP
                ),

            CONSTRAINT FK_QRTZ_CRON_TRIGGERS_QRTZ_TRIGGERS
                FOREIGN KEY
                (
                    SCHED_NAME,
                    TRIGGER_NAME,
                    TRIGGER_GROUP
                )
                REFERENCES dbo.QRTZ_TRIGGERS
                (
                    SCHED_NAME,
                    TRIGGER_NAME,
                    TRIGGER_GROUP
                )
                ON DELETE CASCADE
        );

        CREATE TABLE dbo.QRTZ_SIMPLE_TRIGGERS
        (
            SCHED_NAME       NVARCHAR(120) NOT NULL,
            TRIGGER_NAME     NVARCHAR(150) NOT NULL,
            TRIGGER_GROUP    NVARCHAR(150) NOT NULL,
            REPEAT_COUNT     INT NOT NULL,
            REPEAT_INTERVAL  BIGINT NOT NULL,
            TIMES_TRIGGERED  INT NOT NULL,

            CONSTRAINT PK_QRTZ_SIMPLE_TRIGGERS
                PRIMARY KEY CLUSTERED
                (
                    SCHED_NAME,
                    TRIGGER_NAME,
                    TRIGGER_GROUP
                ),

            CONSTRAINT FK_QRTZ_SIMPLE_TRIGGERS_QRTZ_TRIGGERS
                FOREIGN KEY
                (
                    SCHED_NAME,
                    TRIGGER_NAME,
                    TRIGGER_GROUP
                )
                REFERENCES dbo.QRTZ_TRIGGERS
                (
                    SCHED_NAME,
                    TRIGGER_NAME,
                    TRIGGER_GROUP
                )
                ON DELETE CASCADE
        );

        CREATE TABLE dbo.QRTZ_SIMPROP_TRIGGERS
        (
            SCHED_NAME      NVARCHAR(120) NOT NULL,
            TRIGGER_NAME    NVARCHAR(150) NOT NULL,
            TRIGGER_GROUP   NVARCHAR(150) NOT NULL,
            STR_PROP_1      NVARCHAR(512) NULL,
            STR_PROP_2      NVARCHAR(512) NULL,
            STR_PROP_3      NVARCHAR(512) NULL,
            INT_PROP_1      INT NULL,
            INT_PROP_2      INT NULL,
            LONG_PROP_1     BIGINT NULL,
            LONG_PROP_2     BIGINT NULL,
            DEC_PROP_1      NUMERIC(13,4) NULL,
            DEC_PROP_2      NUMERIC(13,4) NULL,
            BOOL_PROP_1     BIT NULL,
            BOOL_PROP_2     BIT NULL,
            TIME_ZONE_ID    NVARCHAR(80) NULL,

            CONSTRAINT PK_QRTZ_SIMPROP_TRIGGERS
                PRIMARY KEY CLUSTERED
                (
                    SCHED_NAME,
                    TRIGGER_NAME,
                    TRIGGER_GROUP
                ),

            CONSTRAINT FK_QRTZ_SIMPROP_TRIGGERS_QRTZ_TRIGGERS
                FOREIGN KEY
                (
                    SCHED_NAME,
                    TRIGGER_NAME,
                    TRIGGER_GROUP
                )
                REFERENCES dbo.QRTZ_TRIGGERS
                (
                    SCHED_NAME,
                    TRIGGER_NAME,
                    TRIGGER_GROUP
                )
                ON DELETE CASCADE
        );

        CREATE TABLE dbo.QRTZ_BLOB_TRIGGERS
        (
            SCHED_NAME      NVARCHAR(120) NOT NULL,
            TRIGGER_NAME    NVARCHAR(150) NOT NULL,
            TRIGGER_GROUP   NVARCHAR(150) NOT NULL,
            BLOB_DATA       VARBINARY(MAX) NULL,

            CONSTRAINT PK_QRTZ_BLOB_TRIGGERS
                PRIMARY KEY CLUSTERED
                (
                    SCHED_NAME,
                    TRIGGER_NAME,
                    TRIGGER_GROUP
                )
        );

        CREATE TABLE dbo.QRTZ_FIRED_TRIGGERS
        (
            SCHED_NAME         NVARCHAR(120) NOT NULL,
            ENTRY_ID           NVARCHAR(140) NOT NULL,
            TRIGGER_NAME       NVARCHAR(150) NOT NULL,
            TRIGGER_GROUP      NVARCHAR(150) NOT NULL,
            INSTANCE_NAME      NVARCHAR(200) NOT NULL,
            FIRED_TIME         BIGINT NOT NULL,
            SCHED_TIME         BIGINT NOT NULL,
            PRIORITY           INT NOT NULL,
            STATE              NVARCHAR(16) NOT NULL,
            JOB_NAME           NVARCHAR(150) NULL,
            JOB_GROUP          NVARCHAR(150) NULL,
            IS_NONCONCURRENT   BIT NULL,
            REQUESTS_RECOVERY  BIT NULL,
            EXECUTION_GROUP    NVARCHAR(200) NULL,

            CONSTRAINT PK_QRTZ_FIRED_TRIGGERS
                PRIMARY KEY CLUSTERED
                (
                    SCHED_NAME,
                    ENTRY_ID
                )
        );

        CREATE TABLE dbo.QRTZ_PAUSED_TRIGGER_GRPS
        (
            SCHED_NAME     NVARCHAR(120) NOT NULL,
            TRIGGER_GROUP  NVARCHAR(150) NOT NULL,

            CONSTRAINT PK_QRTZ_PAUSED_TRIGGER_GRPS
                PRIMARY KEY CLUSTERED
                (
                    SCHED_NAME,
                    TRIGGER_GROUP
                )
        );

        CREATE TABLE dbo.QRTZ_SCHEDULER_STATE
        (
            SCHED_NAME         NVARCHAR(120) NOT NULL,
            INSTANCE_NAME      NVARCHAR(200) NOT NULL,
            LAST_CHECKIN_TIME  BIGINT NOT NULL,
            CHECKIN_INTERVAL   BIGINT NOT NULL,

            CONSTRAINT PK_QRTZ_SCHEDULER_STATE
                PRIMARY KEY CLUSTERED
                (
                    SCHED_NAME,
                    INSTANCE_NAME
                )
        );

        CREATE TABLE dbo.QRTZ_LOCKS
        (
            SCHED_NAME  NVARCHAR(120) NOT NULL,
            LOCK_NAME   NVARCHAR(40) NOT NULL,

            CONSTRAINT PK_QRTZ_LOCKS
                PRIMARY KEY CLUSTERED
                (
                    SCHED_NAME,
                    LOCK_NAME
                )
        );

        CREATE NONCLUSTERED INDEX IDX_QRTZ_T_G_J
            ON dbo.QRTZ_TRIGGERS (SCHED_NAME, JOB_GROUP, JOB_NAME);

        CREATE NONCLUSTERED INDEX IDX_QRTZ_T_C
            ON dbo.QRTZ_TRIGGERS (SCHED_NAME, CALENDAR_NAME);

        CREATE NONCLUSTERED INDEX IDX_QRTZ_T_N_G_STATE
            ON dbo.QRTZ_TRIGGERS (SCHED_NAME, TRIGGER_GROUP, TRIGGER_STATE);

        CREATE NONCLUSTERED INDEX IDX_QRTZ_T_STATE
            ON dbo.QRTZ_TRIGGERS (SCHED_NAME, TRIGGER_STATE);

        CREATE NONCLUSTERED INDEX IDX_QRTZ_T_N_STATE
            ON dbo.QRTZ_TRIGGERS
            (SCHED_NAME, TRIGGER_NAME, TRIGGER_GROUP, TRIGGER_STATE);

        CREATE NONCLUSTERED INDEX IDX_QRTZ_T_NEXT_FIRE_TIME
            ON dbo.QRTZ_TRIGGERS (SCHED_NAME, NEXT_FIRE_TIME);

        CREATE NONCLUSTERED INDEX IDX_QRTZ_T_NFT_ST
            ON dbo.QRTZ_TRIGGERS
            (SCHED_NAME, TRIGGER_STATE, NEXT_FIRE_TIME);

        CREATE NONCLUSTERED INDEX IDX_QRTZ_T_NFT_ST_MISFIRE
            ON dbo.QRTZ_TRIGGERS
            (SCHED_NAME, MISFIRE_INSTR, NEXT_FIRE_TIME, TRIGGER_STATE);

        CREATE NONCLUSTERED INDEX IDX_QRTZ_T_NFT_ST_MISFIRE_GRP
            ON dbo.QRTZ_TRIGGERS
            (SCHED_NAME, MISFIRE_INSTR, NEXT_FIRE_TIME, TRIGGER_GROUP, TRIGGER_STATE);

        CREATE NONCLUSTERED INDEX IDX_QRTZ_FT_INST_JOB_REQ_RCVRY
            ON dbo.QRTZ_FIRED_TRIGGERS
            (SCHED_NAME, INSTANCE_NAME, REQUESTS_RECOVERY);

        CREATE NONCLUSTERED INDEX IDX_QRTZ_FT_G_J
            ON dbo.QRTZ_FIRED_TRIGGERS
            (SCHED_NAME, JOB_GROUP, JOB_NAME);

        CREATE NONCLUSTERED INDEX IDX_QRTZ_FT_G_T
            ON dbo.QRTZ_FIRED_TRIGGERS
            (SCHED_NAME, TRIGGER_GROUP, TRIGGER_NAME);
    END;

    IF OBJECT_ID(N'Ingestion.t_WorkerHeartbeat', N'U') IS NULL
    BEGIN
        CREATE TABLE Ingestion.t_WorkerHeartbeat
        (
            WorkerHeartbeatId BIGINT IDENTITY(1,1) NOT NULL,
            WorkerName NVARCHAR(120) NOT NULL,
            MachineName NVARCHAR(128) NOT NULL,
            InstanceId NVARCHAR(200) NOT NULL,
            ProcessId INT NULL,
            EnvironmentName NVARCHAR(50) NULL,
            Status TINYINT NOT NULL
                CONSTRAINT DF_WorkerHeartbeat_Status DEFAULT (0),
            StartedAtUtc DATETIMEOFFSET(7) NOT NULL,
            LastHeartbeatAtUtc DATETIMEOFFSET(7) NOT NULL,
            Version NVARCHAR(50) NULL,
            LastError NVARCHAR(4000) NULL,
            UpdatedAtUtc DATETIMEOFFSET(7) NOT NULL
                CONSTRAINT DF_WorkerHeartbeat_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
            RowVersion ROWVERSION NOT NULL,

            CONSTRAINT PK_WorkerHeartbeat
                PRIMARY KEY CLUSTERED (WorkerHeartbeatId),
            CONSTRAINT CK_WorkerHeartbeat_Status
                CHECK (Status IN (0, 1, 2, 3)),
            CONSTRAINT CK_WorkerHeartbeat_ProcessId
                CHECK (ProcessId IS NULL OR ProcessId > 0),
            CONSTRAINT UQ_WorkerHeartbeat_WorkerName_MachineName
                UNIQUE (WorkerName, MachineName)
        );

        CREATE NONCLUSTERED INDEX IX_WorkerHeartbeat_LastHeartbeatAtUtc
            ON Ingestion.t_WorkerHeartbeat (LastHeartbeatAtUtc DESC)
            INCLUDE (WorkerName, MachineName, InstanceId, Status, Version);
    END;

    IF OBJECT_ID(N'Ingestion.t_ScheduledJobStatus', N'U') IS NULL
    BEGIN
        CREATE TABLE Ingestion.t_ScheduledJobStatus
        (
            ScheduledJobStatusId BIGINT IDENTITY(1,1) NOT NULL,
            SchedulerName NVARCHAR(120) NOT NULL,
            JobName NVARCHAR(150) NOT NULL,
            JobGroup NVARCHAR(150) NOT NULL,
            TriggerName NVARCHAR(150) NULL,
            TriggerGroup NVARCHAR(150) NULL,
            Status TINYINT NOT NULL
                CONSTRAINT DF_ScheduledJobStatus_Status DEFAULT (0),
            CronExpression NVARCHAR(120) NULL,
            TimeZoneId NVARCHAR(80) NULL,
            PreviousFireTimeUtc DATETIMEOFFSET(7) NULL,
            NextFireTimeUtc DATETIMEOFFSET(7) NULL,
            LastStartedAtUtc DATETIMEOFFSET(7) NULL,
            LastFinishedAtUtc DATETIMEOFFSET(7) NULL,
            LastDurationMilliseconds BIGINT NULL,
            LastResult NVARCHAR(2000) NULL,
            LastError NVARCHAR(4000) NULL,
            UpdatedAtUtc DATETIMEOFFSET(7) NOT NULL
                CONSTRAINT DF_ScheduledJobStatus_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
            RowVersion ROWVERSION NOT NULL,

            CONSTRAINT PK_ScheduledJobStatus
                PRIMARY KEY CLUSTERED (ScheduledJobStatusId),
            CONSTRAINT UQ_ScheduledJobStatus_Scheduler_Job
                UNIQUE (SchedulerName, JobName, JobGroup),
            CONSTRAINT CK_ScheduledJobStatus_Status
                CHECK (Status IN (0, 1, 2, 3, 4, 5)),
            CONSTRAINT CK_ScheduledJobStatus_Duration
                CHECK (LastDurationMilliseconds IS NULL OR LastDurationMilliseconds >= 0)
        );

        CREATE NONCLUSTERED INDEX IX_ScheduledJobStatus_Status_NextFireTimeUtc
            ON Ingestion.t_ScheduledJobStatus (Status, NextFireTimeUtc)
            INCLUDE (SchedulerName, JobName, JobGroup, LastFinishedAtUtc);
    END;

    IF OBJECT_ID(N'Ingestion.t_SchedulerCommand', N'U') IS NULL
    BEGIN
        CREATE TABLE Ingestion.t_SchedulerCommand
        (
            SchedulerCommandId BIGINT IDENTITY(1,1) NOT NULL,
            CommandType TINYINT NOT NULL,
            Status TINYINT NOT NULL
                CONSTRAINT DF_SchedulerCommand_Status DEFAULT (0),
            RequestedAtUtc DATETIMEOFFSET(7) NOT NULL
                CONSTRAINT DF_SchedulerCommand_RequestedAtUtc DEFAULT (SYSUTCDATETIME()),
            StartedAtUtc DATETIMEOFFSET(7) NULL,
            CompletedAtUtc DATETIMEOFFSET(7) NULL,
            RequestedBy NVARCHAR(200) NULL,
            ParametersJson NVARCHAR(MAX) NULL,
            ResultMessage NVARCHAR(2000) NULL,
            ErrorMessage NVARCHAR(4000) NULL,
            CreatedAtUtc DATETIMEOFFSET(7) NOT NULL
                CONSTRAINT DF_SchedulerCommand_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
            UpdatedAtUtc DATETIMEOFFSET(7) NOT NULL
                CONSTRAINT DF_SchedulerCommand_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
            RowVersion ROWVERSION NOT NULL,

            CONSTRAINT PK_SchedulerCommand
                PRIMARY KEY CLUSTERED (SchedulerCommandId),
            CONSTRAINT CK_SchedulerCommand_CommandType
                CHECK (CommandType IN (1, 2, 3, 4)),
            CONSTRAINT CK_SchedulerCommand_Status
                CHECK (Status IN (0, 1, 2, 3, 4)),
            CONSTRAINT CK_SchedulerCommand_ParametersJson
                CHECK (ParametersJson IS NULL OR ISJSON(ParametersJson) = 1),
            CONSTRAINT CK_SchedulerCommand_Timestamps
                CHECK
                (
                    (StartedAtUtc IS NULL OR StartedAtUtc >= RequestedAtUtc)
                    AND
                    (
                        CompletedAtUtc IS NULL
                        OR
                        (
                            StartedAtUtc IS NOT NULL
                            AND CompletedAtUtc >= StartedAtUtc
                        )
                    )
                )
        );

        CREATE NONCLUSTERED INDEX IX_SchedulerCommand_Status_RequestedAtUtc
            ON Ingestion.t_SchedulerCommand
            (Status, RequestedAtUtc, SchedulerCommandId)
            INCLUDE (CommandType);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
