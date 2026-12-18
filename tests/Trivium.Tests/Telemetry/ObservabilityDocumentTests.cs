using Trivium.Tests.Infrastructure;

namespace Trivium.Tests.Telemetry;

public sealed class ObservabilityDocumentTests
{
    private static readonly string[] _documentedNames =
    [
        "Trivium",
        "trivium.webhook.request",
        "trivium.update.dispatch",
        "trivium.handler.invocation",
        "trivium.deduplication.claim",
        "trivium.client.request",
        "trivium.bot_id",
        "trivium.bot_name",
        "trivium.update_id",
        "trivium.update_kind",
        "trivium.route",
        "trivium.handler",
        "trivium.transport",
        "trivium.outcome",
        "trivium.client.method",
        "trivium.status",
        "trivium.deduplication.result",
        "trivium.update.received.count",
        "trivium.update.processed.count",
        "trivium.update.failed.count",
        "trivium.update.duration",
        "trivium.handler.duration",
        "trivium.client.request.count",
        "trivium.client.request.duration",
        "trivium.deduplication.hit.count",
        "trivium.deduplication.miss.count",
        "trivium.deduplication.duration",
        "trivium.webhook.queue.depth"
    ];

    [Fact]
    public void ObservabilityReference_DocumentsEveryActivityTagAndMetric()
    {
        // Arrange
        var root = RepositoryRootResolver.Resolve();
        var document = File.ReadAllText(
            Path.Combine(root, "docs", "reference", "observability.md"));

        // Act
        var missing = _documentedNames
            .Where(name => !document.Contains(name, StringComparison.Ordinal))
            .ToArray();

        // Assert
        Assert.Empty(missing);
    }
}
