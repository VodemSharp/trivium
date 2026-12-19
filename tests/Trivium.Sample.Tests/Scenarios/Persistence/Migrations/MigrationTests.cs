using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Trivium.Sample.Postgres.Persistence;

namespace Trivium.Sample.Tests.Scenarios.Persistence.Migrations;

[Collection(PersistenceCollectionDefinition.Name)]
public sealed class MigrationTests(PersistenceFixture fixture)
{
    [Fact]
    public async Task MigrateAsync_EmptyDatabase_AppliesOnceAndIsIdempotent()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        await using var database = await fixture.CreateEmptyDatabaseAsync(ct);

        // Act
        var first = await DatabaseMigrator.MigrateAsync(
            database.ConnectionString,
            NullLoggerFactory.Instance,
            ct);

        var second = await DatabaseMigrator.MigrateAsync(
            database.ConnectionString,
            NullLoggerFactory.Instance,
            ct);

        // Assert
        Assert.Equal(1, first);
        Assert.Equal(0, second);

        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync(ct);

        var tableCount = await ScalarAsync<long>(
            connection,
            """
            SELECT count(*)
            FROM information_schema.tables
            WHERE table_schema = 'app' AND table_name = 'conversation_states'
            """,
            ct);

        Assert.Equal(1, tableCount);

        var columns = await ScalarAsync<string>(
            connection,
            """
            SELECT string_agg(column_name, ',' ORDER BY ordinal_position)
            FROM information_schema.columns
            WHERE table_schema = 'app' AND table_name = 'conversation_states'
            """,
            ct);

        Assert.Equal(
            "bot_id,user_id,chat_id,state_key,payload,version,created_at,updated_at",
            columns);

        var payloadType = await ColumnTypeAsync(connection, "payload", ct);
        var versionType = await ColumnTypeAsync(connection, "version", ct);
        var createdAtType = await ColumnTypeAsync(connection, "created_at", ct);
        var updatedAtType = await ColumnTypeAsync(connection, "updated_at", ct);

        Assert.Equal("jsonb", payloadType);
        Assert.Equal("bigint", versionType);
        Assert.Equal("timestamp with time zone", createdAtType);
        Assert.Equal("timestamp with time zone", updatedAtType);

        var indexCount = await ScalarAsync<long>(
            connection,
            """
            SELECT count(*)
            FROM pg_indexes
            WHERE schemaname = 'app'
              AND tablename = 'conversation_states'
              AND indexname = 'ix_conversation_states_updated_at'
            """,
            ct);

        Assert.Equal(1, indexCount);

        var journalCount = await ScalarAsync<long>(
            connection,
            "SELECT count(*) FROM public.schemaversions",
            ct);

        Assert.Equal(1, journalCount);
    }

    [Fact]
    public async Task RunAsync_WithMigrateAndConnectionString_AppliesSchemaAndReturnsZero()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        await using var database = await fixture.CreateEmptyDatabaseAsync(ct);

        var args = new[]
        {
            "--migrate",
            "--ConnectionStrings:trivium=" + database.ConnectionString
        };

        // Act
        var exitCode = await MigrationCommand.RunAsync(args, ct);

        // Assert
        Assert.Equal(0, exitCode);

        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync(ct);

        var tableCount = await ScalarAsync<long>(
            connection,
            """
            SELECT count(*)
            FROM information_schema.tables
            WHERE table_schema = 'app' AND table_name = 'conversation_states'
            """,
            ct);

        Assert.Equal(1, tableCount);
    }

    private static async Task<string> ColumnTypeAsync(
        NpgsqlConnection connection,
        string columnName,
        CancellationToken ct)
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT data_type
            FROM information_schema.columns
            WHERE table_schema = 'app'
              AND table_name = 'conversation_states'
              AND column_name = @columnName
            """,
            connection);

        command.Parameters.AddWithValue("columnName", columnName);

        var result = await command.ExecuteScalarAsync(ct);

        return Assert.IsType<string>(result);
    }

    private static async Task<T> ScalarAsync<T>(
        NpgsqlConnection connection,
        string sql,
        CancellationToken ct)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        var result = await command.ExecuteScalarAsync(ct);

        return Assert.IsType<T>(result);
    }
}
