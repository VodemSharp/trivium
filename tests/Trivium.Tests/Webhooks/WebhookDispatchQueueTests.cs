using Trivium.AspNetCore.Webhooks;
using Trivium.Identifiers;
using Trivium.Testing;
using Trivium.Tests.Infrastructure;

namespace Trivium.Tests.Webhooks;

public sealed class WebhookDispatchQueueTests
{
    private const string BotName = "queue_metrics_test_bot";

    [Fact]
    public async Task TryEnqueue_AndReadAll_TrackQueueDepth()
    {
        // Arrange
        using var metrics = new MetricCollector();
        var queue = new WebhookDispatchQueue(capacity: 2, BotName);
        var update = UpdateBuilder.CreateMessage(updateId: 3);
        var botId = new BotId(918003);

        // Act
        var enqueued = queue.TryEnqueue(botId, update);
        queue.Complete();

        var items = new List<WebhookQueuedUpdate>();

        await foreach (var item in queue.ReadAllAsync(CancellationToken.None))
        {
            items.Add(item);
        }

        // Assert
        Assert.True(enqueued);

        var queued = Assert.Single(items);

        Assert.Equal(3, queued.Update.Id);

        var depthMeasurements = metrics.For("trivium.webhook.queue.depth")
            .Where(measurement => string.Equals(
                measurement.Tag("trivium.bot_name") as string,
                BotName,
                StringComparison.Ordinal))
            .ToArray();

        Assert.Equal([1d, -1d], depthMeasurements.Select(static measurement => measurement.Value));
    }
}
