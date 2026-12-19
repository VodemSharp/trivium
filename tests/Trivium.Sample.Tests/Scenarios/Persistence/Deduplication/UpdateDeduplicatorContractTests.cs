using Trivium.Deduplication;
using Trivium.Identifiers;

namespace Trivium.Sample.Tests.Scenarios.Persistence.Deduplication;

/// <summary>
/// The contract every <see cref="IUpdateDeduplicator"/> implementation must satisfy. Derived tests supply the backend
/// and a way to advance its clock; the in-memory implementation advances a fake clock, a shared backend waits for its
/// short TTLs.
/// </summary>
public abstract class UpdateDeduplicatorContractTests
{
    private static readonly BotId _bot = new(1);

    protected abstract TimeSpan Lease { get; }
    protected abstract TimeSpan Window { get; }

    protected abstract IUpdateDeduplicator CreateDeduplicator();

    protected abstract Task AdvanceAsync(TimeSpan duration);

    [Fact]
    public async Task TryBeginAsync_FirstDelivery_IsAccepted()
    {
        // Arrange
        var deduplicator = CreateDeduplicator();

        // Act
        var result = await deduplicator.TryBeginAsync(_bot, new UpdateId(1), CancellationToken.None);

        // Assert
        Assert.Equal(DeduplicationResult.Accepted, result);
    }

    [Fact]
    public async Task TryBeginAsync_WhileTheLeaseIsLive_IsInProgress()
    {
        // Arrange
        var deduplicator = CreateDeduplicator();

        await deduplicator.TryBeginAsync(_bot, new UpdateId(1), CancellationToken.None);

        // Act
        var result = await deduplicator.TryBeginAsync(_bot, new UpdateId(1), CancellationToken.None);

        // Assert
        Assert.Equal(DeduplicationResult.InProgress, result);
    }

    [Fact]
    public async Task TryBeginAsync_AfterTheLeaseExpires_IsAccepted()
    {
        // Arrange
        var deduplicator = CreateDeduplicator();

        await deduplicator.TryBeginAsync(_bot, new UpdateId(1), CancellationToken.None);
        await AdvanceAsync(Lease + TimeSpan.FromSeconds(1));

        // Act
        var result = await deduplicator.TryBeginAsync(_bot, new UpdateId(1), CancellationToken.None);

        // Assert
        Assert.Equal(DeduplicationResult.Accepted, result);
    }

    [Fact]
    public async Task CompleteAsync_ThenDuplicate_IsDuplicate()
    {
        // Arrange
        var deduplicator = CreateDeduplicator();

        await deduplicator.TryBeginAsync(_bot, new UpdateId(1), CancellationToken.None);
        await deduplicator.CompleteAsync(_bot, new UpdateId(1), CancellationToken.None);

        // Act
        var result = await deduplicator.TryBeginAsync(_bot, new UpdateId(1), CancellationToken.None);

        // Assert
        Assert.Equal(DeduplicationResult.Duplicate, result);
    }

    [Fact]
    public async Task CompleteAsync_KeepsTheEntryForTheWindow()
    {
        // Arrange
        var deduplicator = CreateDeduplicator();

        await deduplicator.TryBeginAsync(_bot, new UpdateId(1), CancellationToken.None);
        await deduplicator.CompleteAsync(_bot, new UpdateId(1), CancellationToken.None);
        await AdvanceAsync(Window / 2);

        // Act
        var insideWindow = await deduplicator.TryBeginAsync(_bot, new UpdateId(1), CancellationToken.None);

        await AdvanceAsync(Window);
        var afterWindow = await deduplicator.TryBeginAsync(_bot, new UpdateId(1), CancellationToken.None);

        // Assert
        Assert.Equal(DeduplicationResult.Duplicate, insideWindow);
        Assert.Equal(DeduplicationResult.Accepted, afterWindow);
    }

    [Fact]
    public async Task AbandonAsync_ThenRetry_IsAccepted()
    {
        // Arrange
        var deduplicator = CreateDeduplicator();

        await deduplicator.TryBeginAsync(_bot, new UpdateId(1), CancellationToken.None);
        await deduplicator.AbandonAsync(_bot, new UpdateId(1), CancellationToken.None);

        // Act
        var result = await deduplicator.TryBeginAsync(_bot, new UpdateId(1), CancellationToken.None);

        // Assert
        Assert.Equal(DeduplicationResult.Accepted, result);
    }

    [Fact]
    public async Task AbandonAsync_WhenTheEntryIsCompleted_DoesNotRemoveIt()
    {
        // Arrange
        var deduplicator = CreateDeduplicator();

        await deduplicator.TryBeginAsync(_bot, new UpdateId(1), CancellationToken.None);
        await deduplicator.CompleteAsync(_bot, new UpdateId(1), CancellationToken.None);
        await deduplicator.AbandonAsync(_bot, new UpdateId(1), CancellationToken.None);

        // Act
        var result = await deduplicator.TryBeginAsync(_bot, new UpdateId(1), CancellationToken.None);

        // Assert
        Assert.Equal(DeduplicationResult.Duplicate, result);
    }

    [Fact]
    public async Task TryBeginAsync_ScopesUpdateIdsPerBot()
    {
        // Arrange
        var deduplicator = CreateDeduplicator();

        await deduplicator.TryBeginAsync(new BotId(1), new UpdateId(1), CancellationToken.None);

        // Act
        var result = await deduplicator.TryBeginAsync(new BotId(2), new UpdateId(1), CancellationToken.None);

        // Assert
        Assert.Equal(DeduplicationResult.Accepted, result);
    }

    [Fact]
    public async Task TryBeginAsync_WithConcurrentDeliveries_AcceptsExactlyOne()
    {
        // Arrange
        var deduplicator = CreateDeduplicator();

        var tasks = Enumerable.Range(0, 32)
            .Select(_ => Task.Run(() => deduplicator
                .TryBeginAsync(_bot, new UpdateId(1), CancellationToken.None)
                .AsTask()));

        // Act
        var results = await Task.WhenAll(tasks);

        // Assert
        Assert.Equal(1, results.Count(result => result is DeduplicationResult.Accepted));
        Assert.Equal(31, results.Count(result => result is DeduplicationResult.InProgress));
    }
}
