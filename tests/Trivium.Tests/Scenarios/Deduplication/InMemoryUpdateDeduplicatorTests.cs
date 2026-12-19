using Microsoft.Extensions.Time.Testing;
using Trivium.Deduplication;
using Trivium.Exceptions;
using Trivium.Identifiers;

namespace Trivium.Tests.Scenarios.Deduplication;

public sealed class InMemoryUpdateDeduplicatorTests : UpdateDeduplicatorContractTests
{
    private static readonly DateTimeOffset _now = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
    private static readonly BotId _bot = new(1);

    private readonly FakeTimeProvider _clock = new(_now);

    protected override TimeSpan Lease => TimeSpan.FromSeconds(30);
    protected override TimeSpan Window => TimeSpan.FromMinutes(5);

    protected override IUpdateDeduplicator CreateDeduplicator()
    {
        return CreateDeduplicator(capacity: 10);
    }

    protected override Task AdvanceAsync(TimeSpan duration)
    {
        _clock.Advance(duration);

        return Task.CompletedTask;
    }

    [Fact]
    public async Task TryBeginAsync_WhenFull_EvictsTheEarliestEntry()
    {
        // Arrange
        var deduplicator = CreateDeduplicator(capacity: 2);

        await deduplicator.TryBeginAsync(_bot, new UpdateId(1), CancellationToken.None);
        await deduplicator.TryBeginAsync(_bot, new UpdateId(2), CancellationToken.None);
        await deduplicator.TryBeginAsync(_bot, new UpdateId(3), CancellationToken.None);

        // Act
        var evicted = await deduplicator.TryBeginAsync(_bot, new UpdateId(1), CancellationToken.None);
        var retained = await deduplicator.TryBeginAsync(_bot, new UpdateId(3), CancellationToken.None);

        // Assert
        Assert.Equal(DeduplicationResult.Accepted, evicted);
        Assert.Equal(DeduplicationResult.InProgress, retained);
    }

    [Fact]
    public async Task TryBeginAsync_WhenTheTokenIsCanceled_Throws()
    {
        // Arrange
        var deduplicator = CreateDeduplicator();
        using var cts = new CancellationTokenSource();

        await cts.CancelAsync();

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => deduplicator
            .TryBeginAsync(_bot, new UpdateId(1), cts.Token)
            .AsTask());
    }

    [Fact]
    public void Constructor_WhenOptionsIsNull_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new InMemoryUpdateDeduplicator(null!));

        // Assert
        Assert.Equal("options", exception.ParamName);
    }

    [Fact]
    public void Constructor_WithANonPositiveLease_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            () => new InMemoryUpdateDeduplicator(new DeduplicationOptions
            {
                Lease = TimeSpan.Zero
            }));

        // Assert
        Assert.Contains("lease", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Constructor_WithANonPositiveWindow_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            () => new InMemoryUpdateDeduplicator(new DeduplicationOptions
            {
                Window = TimeSpan.Zero
            }));

        // Assert
        Assert.Contains("window", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Constructor_WithANonPositiveCapacity_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            () => new InMemoryUpdateDeduplicator(new DeduplicationOptions
            {
                Capacity = 0
            }));

        // Assert
        Assert.Contains("capacity", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private InMemoryUpdateDeduplicator CreateDeduplicator(int capacity)
    {
        var options = new DeduplicationOptions
        {
            Lease = Lease,
            Window = Window,
            Capacity = capacity
        };

        return new InMemoryUpdateDeduplicator(options, _clock);
    }
}
