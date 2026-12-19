using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Trivium.Deduplication;
using Trivium.Sample.Redis.Services;

namespace Trivium.Sample.Tests.Scenarios.Persistence.Deduplication;

[Collection(PersistenceCollectionDefinition.Name)]
public sealed class RedisUpdateDeduplicatorContractTests(PersistenceFixture fixture) : UpdateDeduplicatorContractTests
{
    private static readonly TimeSpan _lease = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan _window = TimeSpan.FromSeconds(2);

    private readonly IDatabase _database = fixture.CreateRedisDatabase();

    protected override TimeSpan Lease => _lease;
    protected override TimeSpan Window => _window;

    protected override IUpdateDeduplicator CreateDeduplicator()
    {
        var options = Options.Create(new DeduplicationOptions
        {
            Lease = _lease,
            Window = _window,
            Capacity = 10
        });

        return new RedisUpdateDeduplicator(_database, options);
    }

    protected override Task AdvanceAsync(TimeSpan duration)
    {
        return Task.Delay(duration);
    }
}
