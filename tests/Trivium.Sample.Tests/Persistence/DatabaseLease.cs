namespace Trivium.Sample.Tests.Persistence;

public sealed class DatabaseLease(PersistenceFixture fixture, string name, string connectionString) : IAsyncDisposable
{
    public string ConnectionString { get; } = connectionString;

    public async ValueTask DisposeAsync()
    {
        await fixture.DropDatabaseAsync(name);
    }
}
