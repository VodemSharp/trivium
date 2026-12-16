extern alias AppHost;

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using StackExchange.Redis;
using Trivium.Sample.Postgres.Persistence;

namespace Trivium.Sample.Tests.Persistence;

// ReSharper disable once ClassNeverInstantiated.Global
public sealed class PersistenceFixture : IAsyncLifetime
{
    private DistributedApplication? _app;
    private NpgsqlConnectionStringBuilder? _admin;
    private string? _templateName;
    private ConnectionMultiplexer? _redis;
    private int _redisDatabase;

    public DistributedApplication App => _app ?? throw new InvalidOperationException("The AppHost is not running.");

    private ConnectionMultiplexer Redis => _redis ?? throw new InvalidOperationException("Redis is not connected.");

    public async ValueTask InitializeAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var ct = timeout.Token;

        var builder = await DistributedApplicationTestingBuilder.CreateAsync<AppHost::Projects.Trivium_AppHost>(ct);
        var app = await builder.BuildAsync(ct);

        _app = app;

        await app.StartAsync(ct);

        var notifications = app.Services.GetRequiredService<ResourceNotificationService>();

        await notifications.WaitForResourceAsync("postgres-sample", KnownResourceStates.Running, ct);

        var triviumConnectionString = await app.GetConnectionStringAsync("trivium", ct)
            ?? throw new InvalidOperationException(
                "The AppHost did not expose the trivium database connection string.");

        var redisConnectionString = await app.GetConnectionStringAsync("redis", ct)
            ?? throw new InvalidOperationException("The AppHost did not expose the Redis connection string.");

        var admin = new NpgsqlConnectionStringBuilder(triviumConnectionString)
        {
            Database = "postgres",
            Pooling = false
        };

        _admin = admin;
        _redis = await ConnectionMultiplexer.ConnectAsync(redisConnectionString);
        _templateName = "trivium_template_" + Guid.NewGuid().ToString("N");

        await ExecuteAdminAsync($"CREATE DATABASE \"{_templateName}\"", ct);

        var template = new NpgsqlConnectionStringBuilder(admin.ConnectionString)
        {
            Database = _templateName,
            Pooling = false
        };

        await DatabaseMigrator.MigrateAsync(template.ConnectionString, NullLoggerFactory.Instance, ct);
    }

    public async Task<DatabaseLease> CreateDatabaseAsync(CancellationToken ct)
    {
        var name = "trivium_test_" + Guid.NewGuid().ToString("N");

        await ExecuteAdminAsync($"CREATE DATABASE \"{name}\" TEMPLATE \"{_templateName}\"", ct);

        return new DatabaseLease(this, name, BuildConnectionString(name));
    }

    public async Task<DatabaseLease> CreateEmptyDatabaseAsync(CancellationToken ct)
    {
        var name = "trivium_test_" + Guid.NewGuid().ToString("N");

        await ExecuteAdminAsync($"CREATE DATABASE \"{name}\"", ct);

        return new DatabaseLease(this, name, BuildConnectionString(name));
    }

    public IDatabase CreateRedisDatabase()
    {
        var index = Interlocked.Increment(ref _redisDatabase) % 15 + 1;

        return Redis.GetDatabase(index);
    }

    internal Task DropDatabaseAsync(string name)
    {
        return ExecuteAdminAsync($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)", CancellationToken.None);
    }

    public async ValueTask DisposeAsync()
    {
        if (_redis is not null)
        {
            await _redis.DisposeAsync();
        }

        if (_templateName is not null)
        {
            await DropDatabaseAsync(_templateName);
        }

        if (_app is not null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
    }

    private string BuildConnectionString(string database)
    {
        var admin = _admin ?? throw new InvalidOperationException("The AppHost is not running.");
        var builder = new NpgsqlConnectionStringBuilder(admin.ConnectionString)
        {
            Database = database
        };

        return builder.ConnectionString;
    }

    private async Task ExecuteAdminAsync(string sql, CancellationToken ct)
    {
        var admin = _admin ?? throw new InvalidOperationException("The AppHost is not running.");

        await using var connection = new NpgsqlConnection(admin.ConnectionString);
        await connection.OpenAsync(ct);

        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(ct);
    }
}
