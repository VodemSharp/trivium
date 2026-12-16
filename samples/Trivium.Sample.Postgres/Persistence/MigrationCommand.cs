
namespace Trivium.Sample.Postgres.Persistence;

/// <summary>Runs the one-shot migration mode selected by <c>--migrate</c>.</summary>
public static partial class MigrationCommand
{
    private static readonly string _basePath = AppContext.BaseDirectory;

    /// <summary>Reads the connection string from configuration, runs the migration and returns the exit code.</summary>
    /// <param name="args">The process arguments.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>Zero when the migration succeeded; otherwise one.</returns>
    public static async Task<int> RunAsync(string[] args, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(args);

        var filtered = args
            .Where(static argument => !string.Equals(argument, "--migrate", StringComparison.Ordinal))
            .ToArray();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(_basePath)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .AddEnvironmentVariables()
            .AddCommandLine(filtered)
            .Build();

        using var loggerFactory = LoggerFactory.Create(logging =>
        {
            logging.AddJsonConsole();
            logging.SetMinimumLevel(LogLevel.Information);
        });

        var logger = loggerFactory.CreateLogger("Trivium.Sample.Postgres.Migration");
        var connectionString = configuration.GetConnectionString("trivium");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            LogMissingConnectionString(logger);

            return 1;
        }

        try
        {
            var count = await DatabaseMigrator.MigrateAsync(connectionString, loggerFactory, ct);

            LogMigrationCompleted(logger, count);

            return 0;
        }
        catch (Exception exception)
        {
            LogMigrationFailed(logger, exception);

            return 1;
        }
    }

    [LoggerMessage(
        EventId = 1,
        EventName = "ConnectionStringMissing",
        Level = LogLevel.Error,
        Message = "No PostgreSQL connection string was configured; set ConnectionStrings:trivium or ConnectionStrings__trivium.")]
    private static partial void LogMissingConnectionString(ILogger logger);

    [LoggerMessage(
        EventId = 2,
        EventName = "MigrationCompleted",
        Level = LogLevel.Information,
        Message = "Database migration completed; {ScriptCount} script(s) applied.")]
    private static partial void LogMigrationCompleted(ILogger logger, int scriptCount);

    [LoggerMessage(
        EventId = 3,
        EventName = "MigrationFailed",
        Level = LogLevel.Error,
        Message = "Database migration failed.")]
    private static partial void LogMigrationFailed(ILogger logger, Exception exception);
}
