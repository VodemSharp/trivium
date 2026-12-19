using Microsoft.Extensions.Logging.Abstractions;
using Trivium.Deduplication;
using Trivium.Dispatch;
using Trivium.Identifiers;
using Trivium.Testing.Builders;

namespace Trivium.Tests.Scenarios.Deduplication;

public sealed class UpdateDeduplicationFilterTests
{
    private static readonly BotId _bot = new(1);

    [Fact]
    public async Task FilterAsync_WhenAccepted_Continues()
    {
        // Arrange
        var deduplicator = new RecordingDeduplicator(DeduplicationResult.Accepted);
        var filter = CreateFilter(deduplicator);

        // Act
        var outcome = await filter.FilterAsync(_bot, UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Equal(IngressOutcome.Continue, outcome);
        Assert.Equal(1, deduplicator.BeginCalls);
    }

    [Fact]
    public async Task FilterAsync_WhenDuplicate_Acknowledges()
    {
        // Arrange
        var deduplicator = new RecordingDeduplicator(DeduplicationResult.Duplicate);
        var filter = CreateFilter(deduplicator);

        // Act
        var outcome = await filter.FilterAsync(_bot, UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Equal(IngressOutcome.Acknowledge, outcome);
    }

    [Fact]
    public async Task FilterAsync_WhenInProgress_Defers()
    {
        // Arrange
        var deduplicator = new RecordingDeduplicator(DeduplicationResult.InProgress);
        var filter = CreateFilter(deduplicator);

        // Act
        var outcome = await filter.FilterAsync(_bot, UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Equal(IngressOutcome.Defer, outcome);
    }

    [Fact]
    public async Task FilterAsync_WhenTheUpdateIdIsNotPositive_ContinuesWithoutTheBackend()
    {
        // Arrange
        var deduplicator = new RecordingDeduplicator(DeduplicationResult.Accepted);
        var filter = CreateFilter(deduplicator);
        var update = UpdateBuilder.CreateMessage(updateId: 0);

        // Act
        var outcome = await filter.FilterAsync(_bot, update, CancellationToken.None);

        // Assert
        Assert.Equal(IngressOutcome.Continue, outcome);
        Assert.Equal(0, deduplicator.BeginCalls);
    }

    [Fact]
    public async Task FilterAsync_WithAnUnknownResult_Throws()
    {
        // Arrange
        var deduplicator = new RecordingDeduplicator((DeduplicationResult)99);
        var filter = CreateFilter(deduplicator);

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => filter
            .FilterAsync(_bot, UpdateBuilder.CreateMessage(), CancellationToken.None)
            .AsTask());

        // Assert
        Assert.Contains("99", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FilterAsync_WhenTheBackendThrows_Continues()
    {
        // Arrange
        var deduplicator = new RecordingDeduplicator(DeduplicationResult.Accepted)
        {
            BeginException = new InvalidOperationException("backend down")
        };

        var filter = CreateFilter(deduplicator);

        // Act
        var outcome = await filter.FilterAsync(_bot, UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Equal(IngressOutcome.Continue, outcome);
        Assert.Equal(1, deduplicator.BeginCalls);
    }

    [Fact]
    public async Task FilterAsync_WhenTheBackendCancels_Propagates()
    {
        // Arrange
        using var cts = new CancellationTokenSource();

        await cts.CancelAsync();

        var deduplicator = new RecordingDeduplicator(DeduplicationResult.Accepted)
        {
            BeginException = new OperationCanceledException(cts.Token)
        };

        var filter = CreateFilter(deduplicator);

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => filter
            .FilterAsync(_bot, UpdateBuilder.CreateMessage(), cts.Token)
            .AsTask());
    }

    [Fact]
    public async Task CompleteAsync_CallsTheBackendWithTheBotAndUpdate()
    {
        // Arrange
        var deduplicator = new RecordingDeduplicator(DeduplicationResult.Accepted);
        var filter = CreateFilter(deduplicator);
        var update = UpdateBuilder.CreateMessage(updateId: 7);

        // Act
        await filter.CompleteAsync(new BotId(2), update, CancellationToken.None);

        // Assert
        Assert.Equal(1, deduplicator.CompleteCalls);
        Assert.Equal(new BotId(2), deduplicator.LastBotId);
        Assert.Equal(new UpdateId(7), deduplicator.LastUpdateId);
    }

    [Fact]
    public async Task AbandonAsync_CallsTheBackendWithTheBotAndUpdate()
    {
        // Arrange
        var deduplicator = new RecordingDeduplicator(DeduplicationResult.Accepted);
        var filter = CreateFilter(deduplicator);
        var update = UpdateBuilder.CreateMessage(updateId: 7);

        // Act
        await filter.AbandonAsync(new BotId(2), update, CancellationToken.None);

        // Assert
        Assert.Equal(1, deduplicator.AbandonCalls);
        Assert.Equal(new BotId(2), deduplicator.LastBotId);
        Assert.Equal(new UpdateId(7), deduplicator.LastUpdateId);
    }

    [Fact]
    public async Task CompleteAsync_WhenTheBackendThrows_DoesNotThrow()
    {
        // Arrange
        var deduplicator = new RecordingDeduplicator(DeduplicationResult.Accepted)
        {
            CompleteException = new InvalidOperationException("backend down")
        };

        var filter = CreateFilter(deduplicator);

        // Act
        await filter.CompleteAsync(_bot, UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Equal(1, deduplicator.CompleteCalls);
    }

    [Fact]
    public async Task AbandonAsync_WhenTheBackendThrows_DoesNotThrow()
    {
        // Arrange
        var deduplicator = new RecordingDeduplicator(DeduplicationResult.Accepted)
        {
            AbandonException = new InvalidOperationException("backend down")
        };

        var filter = CreateFilter(deduplicator);

        // Act
        await filter.AbandonAsync(_bot, UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Equal(1, deduplicator.AbandonCalls);
    }

    private static UpdateDeduplicationFilter CreateFilter(IUpdateDeduplicator deduplicator)
    {
        return new UpdateDeduplicationFilter(
            deduplicator,
            NullLogger<UpdateDeduplicationFilter>.Instance);
    }

    private sealed class RecordingDeduplicator(DeduplicationResult result) : IUpdateDeduplicator
    {
        public int BeginCalls { get; private set; }
        public int CompleteCalls { get; private set; }
        public int AbandonCalls { get; private set; }
        public BotId LastBotId { get; private set; }
        public UpdateId LastUpdateId { get; private set; }
        public Exception? BeginException { get; init; }
        public Exception? CompleteException { get; init; }
        public Exception? AbandonException { get; init; }

        public ValueTask<DeduplicationResult> TryBeginAsync(BotId botId, UpdateId updateId, CancellationToken ct)
        {
            BeginCalls++;
            LastBotId = botId;
            LastUpdateId = updateId;

            return BeginException is null
                ? ValueTask.FromResult(result)
                : throw BeginException;
        }

        public ValueTask CompleteAsync(BotId botId, UpdateId updateId, CancellationToken ct)
        {
            CompleteCalls++;
            LastBotId = botId;
            LastUpdateId = updateId;

            return CompleteException is null
                ? ValueTask.CompletedTask
                : throw CompleteException;
        }

        public ValueTask AbandonAsync(BotId botId, UpdateId updateId, CancellationToken ct)
        {
            AbandonCalls++;
            LastBotId = botId;
            LastUpdateId = updateId;

            return AbandonException is null
                ? ValueTask.CompletedTask
                : throw AbandonException;
        }
    }
}
