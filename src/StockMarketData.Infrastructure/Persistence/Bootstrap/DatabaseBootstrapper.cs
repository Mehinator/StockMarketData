using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StockMarketData.Infrastructure.Options;

namespace StockMarketData.Infrastructure.Persistence.Bootstrap;

public sealed partial class DatabaseBootstrapper
{
    private const string ConnectionStringName = "StockMarketDb";
    private const string ScriptResourceMarker = ".Persistence.Bootstrap.Scripts.";

    private static readonly string[] RequiredTables =
    [
        "Ingestion.t_ApiDailyUsage",
        "Ingestion.t_ApiResponse",
        "Ingestion.t_IndicatorSnapshot",
        "Ingestion.t_MarketDayQueue",
        "Ingestion.t_SymbolHistory",
        "Ingestion.t_SymbolHistoryQueue",
        "Ingestion.t_SymbolSnapshot",
        "Ingestion.t_SyncRun",
        "Ingestion.t_ScheduledJobStatus",
        "Ingestion.t_SchedulerCommand",
        "Ingestion.t_WorkerHeartbeat",
        "Market.t_DailySymbolMarketData",
        "dbo.QRTZ_BLOB_TRIGGERS",
        "dbo.QRTZ_CALENDARS",
        "dbo.QRTZ_CRON_TRIGGERS",
        "dbo.QRTZ_FIRED_TRIGGERS",
        "dbo.QRTZ_JOB_DETAILS",
        "dbo.QRTZ_LOCKS",
        "dbo.QRTZ_PAUSED_TRIGGER_GRPS",
        "dbo.QRTZ_SCHEDULER_STATE",
        "dbo.QRTZ_SIMPLE_TRIGGERS",
        "dbo.QRTZ_SIMPROP_TRIGGERS",
        "dbo.QRTZ_TRIGGERS"
    ];

    private readonly IConfiguration _configuration;
    private readonly DatabaseBootstrapOptions _options;
    private readonly ILogger<DatabaseBootstrapper> _logger;

    public DatabaseBootstrapper(
        IConfiguration configuration,
        IOptions<DatabaseBootstrapOptions> options,
        ILogger<DatabaseBootstrapper> logger)
    {
        _configuration = configuration;
        _options = options.Value;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Database bootstrap is disabled.");
            return;
        }

        _options.Validate();

        var connectionString = _configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"ConnectionStrings:{ConnectionStringName} is not configured.");

        var targetBuilder = new SqlConnectionStringBuilder(connectionString);
        var databaseName = targetBuilder.InitialCatalog;

        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new InvalidOperationException(
                $"ConnectionStrings:{ConnectionStringName} must contain Database/Initial Catalog.");
        }

        await EnsureDatabaseExistsAsync(
            targetBuilder,
            databaseName,
            cancellationToken);

        await ApplySchemaScriptsAsync(
            targetBuilder.ConnectionString,
            databaseName,
            cancellationToken);
    }

    private async Task EnsureDatabaseExistsAsync(
        SqlConnectionStringBuilder targetBuilder,
        string databaseName,
        CancellationToken cancellationToken)
    {
        var masterBuilder = new SqlConnectionStringBuilder(targetBuilder.ConnectionString)
        {
            InitialCatalog = "master",
            ApplicationName = "StockMarketData.DatabaseBootstrap"
        };

        await using var connection = new SqlConnection(masterBuilder.ConnectionString);

        try
        {
            await connection.OpenAsync(cancellationToken);
        }
        catch (SqlException exception)
        {
            throw new InvalidOperationException(
                "Cannot connect to SQL Server. Verify that SQL Server is installed/running and the configured account can connect to the instance.",
                exception);
        }

        var lockResource = $"StockMarketData.DatabaseCreate:{databaseName}";
        await AcquireSessionLockAsync(connection, lockResource, cancellationToken);

        try
        {
            if (await DatabaseExistsAsync(connection, databaseName, cancellationToken))
            {
                return;
            }

            if (!_options.CreateDatabaseIfMissing)
            {
                throw new InvalidOperationException(
                    $"Database '{databaseName}' does not exist and automatic database creation is disabled.");
            }

            var quotedDatabaseName = QuoteIdentifier(databaseName);

            await using var command = connection.CreateCommand();
            command.CommandText = $"CREATE DATABASE {quotedDatabaseName};";
            command.CommandTimeout = _options.CommandTimeoutSeconds;

            try
            {
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            catch (SqlException exception)
            {
                throw new InvalidOperationException(
                    $"Database '{databaseName}' does not exist and could not be created. The SQL login/service account must have CREATE DATABASE permission for first-time setup.",
                    exception);
            }

            _logger.LogInformation(
                "Database {DatabaseName} was created successfully.",
                databaseName);
        }
        finally
        {
            await ReleaseSessionLockAsync(connection, lockResource, cancellationToken);
        }
    }

    private async Task ApplySchemaScriptsAsync(
        string connectionString,
        string databaseName,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);

        try
        {
            await connection.OpenAsync(cancellationToken);
        }
        catch (SqlException exception)
        {
            throw new InvalidOperationException(
                $"Database '{databaseName}' exists, but the application cannot connect to it. Verify database permissions for the configured account.",
                exception);
        }

        var lockResource = $"StockMarketData.SchemaBootstrap:{databaseName}";
        await AcquireSessionLockAsync(connection, lockResource, cancellationToken);

        try
        {
            var assembly = typeof(DatabaseBootstrapper).Assembly;
            var resourceNames = assembly
                .GetManifestResourceNames()
                .Where(name =>
                    name.Contains(ScriptResourceMarker, StringComparison.Ordinal) &&
                    name.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();

            if (resourceNames.Length == 0)
            {
                throw new InvalidOperationException(
                    "No embedded database bootstrap SQL scripts were found.");
            }

            foreach (var resourceName in resourceNames)
            {
                var sql = await ReadEmbeddedScriptAsync(
                    assembly,
                    resourceName,
                    cancellationToken);

                await ExecuteScriptAsync(connection, resourceName, sql, cancellationToken);
            }

            await ValidateRequiredTablesAsync(connection, cancellationToken);

            _logger.LogInformation(
                "Database bootstrap completed successfully for {DatabaseName}.",
                databaseName);
        }
        finally
        {
            await ReleaseSessionLockAsync(connection, lockResource, cancellationToken);
        }
    }

    private async Task ExecuteScriptAsync(
        SqlConnection connection,
        string resourceName,
        string sql,
        CancellationToken cancellationToken)
    {
        var batches = GoBatchSeparatorRegex()
            .Split(sql)
            .Select(batch => batch.Trim())
            .Where(batch => batch.Length > 0)
            .ToArray();

        foreach (var batch in batches)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = batch;
            command.CommandTimeout = _options.CommandTimeoutSeconds;

            try
            {
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            catch (SqlException exception)
            {
                throw new InvalidOperationException(
                    $"Database bootstrap script '{ShortResourceName(resourceName)}' failed.",
                    exception);
            }
        }
    }

    private static async Task<string> ReadEmbeddedScriptAsync(
        Assembly assembly,
        string resourceName,
        CancellationToken cancellationToken)
    {
        await using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException(
                $"Embedded SQL resource '{resourceName}' could not be opened.");

        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(cancellationToken);
    }

    private async Task ValidateRequiredTablesAsync(
        SqlConnection connection,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                SCHEMA_NAME(t.schema_id) + N'.' + t.name
            FROM sys.tables AS t;
            """;

        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = _options.CommandTimeoutSeconds;

        var existingTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            existingTables.Add(reader.GetString(0));
        }

        var missingTables = RequiredTables
            .Where(table => !existingTables.Contains(table))
            .ToArray();

        if (missingTables.Length > 0)
        {
            throw new InvalidOperationException(
                "Database bootstrap finished but required tables are still missing: " +
                string.Join(", ", missingTables));
        }
    }

    private async Task AcquireSessionLockAsync(
        SqlConnection connection,
        string resource,
        CancellationToken cancellationToken)
    {
        const string sql = """
            DECLARE @Result INT;

            EXEC @Result = sys.sp_getapplock
                 @Resource = @Resource,
                 @LockMode = N'Exclusive',
                 @LockOwner = N'Session',
                 @LockTimeout = @LockTimeout;

            SELECT @Result;
            """;

        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = _options.LockTimeoutSeconds + 10;
        command.Parameters.AddWithValue("@Resource", resource);
        command.Parameters.AddWithValue(
            "@LockTimeout",
            checked(_options.LockTimeoutSeconds * 1000));

        var result = Convert.ToInt32(
            await command.ExecuteScalarAsync(cancellationToken));

        if (result < 0)
        {
            throw new InvalidOperationException(
                $"Could not acquire database bootstrap lock. sp_getapplock result: {result}.");
        }
    }

    private static async Task ReleaseSessionLockAsync(
        SqlConnection connection,
        string resource,
        CancellationToken cancellationToken)
    {
        if (connection.State != System.Data.ConnectionState.Open)
        {
            return;
        }

        const string sql = """
            EXEC sys.sp_releaseapplock
                 @Resource = @Resource,
                 @LockOwner = N'Session';
            """;

        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("@Resource", resource);

        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        catch
        {
            // The SQL session itself releases session-owned locks when disposed.
        }
    }

    private static async Task<bool> DatabaseExistsAsync(
        SqlConnection connection,
        string databaseName,
        CancellationToken cancellationToken)
    {
        const string sql = "SELECT CASE WHEN DB_ID(@DatabaseName) IS NULL THEN 0 ELSE 1 END;";

        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("@DatabaseName", databaseName);

        return Convert.ToInt32(
            await command.ExecuteScalarAsync(cancellationToken)) == 1;
    }

    private static string QuoteIdentifier(string identifier) =>
        $"[{identifier.Replace("]", "]]", StringComparison.Ordinal)}]";

    private static string ShortResourceName(string resourceName)
    {
        var markerIndex = resourceName.IndexOf(
            ScriptResourceMarker,
            StringComparison.Ordinal);

        return markerIndex >= 0
            ? resourceName[(markerIndex + ScriptResourceMarker.Length)..]
            : resourceName;
    }

    [GeneratedRegex(
        @"^\s*GO\s*(?:;\s*)?(?:--.*)?$",
        RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex GoBatchSeparatorRegex();
}
