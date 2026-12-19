using System.Data;
using DbUp;
using Npgsql;

namespace Trivium.Sample.Postgres.Persistence;

/// <summary>Applies the sample's forward-only SQL scripts with DbUp under a PostgreSQL advisory lock.</summary>
public static class DatabaseMigrator
{
    private const string AdvisoryLockName = "trivium:sample:persistence:migration";

    private static readonly string _scriptsPath = Path.Combine(AppContext.BaseDirectory, "Persistence", "Migrations");

    /// <summary>Applies every pending script and returns how many scripts ran.</summary>
    /// <param name="connectionString">The PostgreSQL connection string.</param>
    /// <param name="loggerFactory">The logger factory DbUp streams its upgrade log to.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The number of scripts applied; zero when the database is already up to date.</returns>
    public static async Task<int> MigrateAsync(
        string connectionString,
        ILoggerFactory loggerFactory,
        CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentNullException.ThrowIfNull(loggerFactory);
        ct.ThrowIfCancellationRequested();

        await using var lockConnection = new NpgsqlConnection(connectionString);
        await lockConnection.OpenAsync(ct);
        await ExecuteLockCommandAsync(
            lockConnection,
            "SELECT pg_advisory_lock(hashtextextended(@name, 0))",
            ct);

        try
        {
            ct.ThrowIfCancellationRequested();

            var engine = DeployChanges.To
                .PostgresqlDatabase(connectionString)
                .WithScriptsFromFileSystem(_scriptsPath)
                .JournalToPostgresqlTable("public", "schemaversions")
                .LogTo(loggerFactory)
                .Build();

            var result = engine.PerformUpgrade();
            ct.ThrowIfCancellationRequested();

            return result.Successful
                ? result.Scripts.Count()
                : throw new InvalidOperationException("Database migration failed.", result.Error);
        }
        finally
        {
            if (lockConnection.State is ConnectionState.Open)
            {
                await ExecuteLockCommandAsync(
                    lockConnection,
                    "SELECT pg_advisory_unlock(hashtextextended(@name, 0))",
                    CancellationToken.None);
            }
        }
    }

    private static async Task ExecuteLockCommandAsync(
        NpgsqlConnection connection,
        string sql,
        CancellationToken ct)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("name", AdvisoryLockName);

        await command.ExecuteNonQueryAsync(ct);
    }
}
