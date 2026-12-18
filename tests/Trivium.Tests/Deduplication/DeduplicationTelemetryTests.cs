using Microsoft.Extensions.Logging.Abstractions;
using Trivium.Deduplication;
using Trivium.Dispatch;
using Trivium.Identifiers;
using Trivium.Testing;
using Trivium.Tests.Infrastructure;

namespace Trivium.Tests.Deduplication;

public sealed class DeduplicationTelemetryTests
{
    private const long BotId = 918002;

    [Fact]
    public async Task FilterAsync_RecordsAcceptedAndDuplicateActivityAndHitMissMetrics()
    {
        // Arrange
        using var activities = new ActivityCollector();
        using var metrics = new MetricCollector();
        var options = new DeduplicationOptions
        {
            Lease = TimeSpan.FromMinutes(1),
            Window = TimeSpan.FromMinutes(1),
            Capacity = 10
        };

        var deduplicator = new InMemoryUpdateDeduplicator(options);
        var filter = new UpdateDeduplicationFilter(
            deduplicator,
            NullLogger<UpdateDeduplicationFilter>.Instance);

        var update = UpdateBuilder.CreateMessage(updateId: 7);

        // Act
        var first = await filter.FilterAsync(new BotId(BotId), update, CancellationToken.None);
        await filter.CompleteAsync(new BotId(BotId), update, CancellationToken.None);
        var second = await filter.FilterAsync(new BotId(BotId), update, CancellationToken.None);

        // Assert
        Assert.Equal(IngressOutcome.Continue, first);
        Assert.Equal(IngressOutcome.Acknowledge, second);

        var dedupActivities = activities.Activities
            .Where(activity =>
                string.Equals(activity.DisplayName, "trivium.deduplication.claim", StringComparison.Ordinal) &&
                Equals(activity.GetTagItem("trivium.bot_id"), BotId))
            .ToArray();

        Assert.Equal(2, dedupActivities.Length);
        Assert.Equal("accepted", dedupActivities[0].GetTagItem("trivium.deduplication.result"));
        Assert.Equal("duplicate", dedupActivities[1].GetTagItem("trivium.deduplication.result"));

        var misses = metrics.For("trivium.deduplication.miss.count")
            .Where(measurement => Equals(measurement.Tag("trivium.bot_id"), BotId))
            .ToArray();

        var hits = metrics.For("trivium.deduplication.hit.count")
            .Where(measurement => Equals(measurement.Tag("trivium.bot_id"), BotId))
            .ToArray();

        var miss = Assert.Single(misses);
        var hit = Assert.Single(hits);

        Assert.Equal(1, miss.Value);
        Assert.Equal(1, hit.Value);
        Assert.Equal(2, metrics.For("trivium.deduplication.duration")
            .Count(measurement => Equals(measurement.Tag("trivium.bot_id"), BotId)));
    }
}
