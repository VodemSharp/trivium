using System.Text.Json;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Trivium.Identifiers;
using Trivium.Sample.Postgres.Enums;
using Trivium.Sample.Postgres.Persistence.Models;
using Trivium.Sample.Postgres.Persistence.Repositories;
using Trivium.Sample.Postgres.ValueObjects;

namespace Trivium.Sample.Tests.Scenarios.Persistence.State;

[Collection(PersistenceCollectionDefinition.Name)]
public sealed class ConversationStateRepositoryTests(PersistenceFixture fixture)
{
    private static readonly BotId _bot = new(100);
    private static readonly UserId _user = new(42);
    private static readonly DateTimeOffset _now = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    [Fact]
    public async Task UpsertAsync_ThenFind_RoundTripsTypedPayloadAndVersion()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var clock = new FakeTimeProvider(_now);

        await using var database = await fixture.CreateDatabaseAsync(ct);
        await using var dataSource = NpgsqlDataSource.Create(database.ConnectionString);

        var repository = new ConversationStateRepository(dataSource, clock);
        var key = new ConversationStateKey(
            _bot,
            _user,
            new ChatId(-1001),
            ConversationStateName.Onboarding);

        // Act
        var created = await repository.UpsertAsync(
            key,
            new FlowState(1, FlowStatus.Started),
            ct);

        var read = await repository.FindAsync(key, ct);

        clock.Advance(TimeSpan.FromMinutes(5));

        var updated = await repository.UpsertAsync(
            key,
            new FlowState(2, FlowStatus.Continued),
            ct);

        // Assert
        Assert.Equal(1, created.Version);
        Assert.Equal(_now, created.CreatedAt);
        Assert.Equal(_now, created.UpdatedAt);
        Assert.Equal(new FlowState(1, FlowStatus.Started), created.Payload);

        Assert.NotNull(read);
        Assert.Equal(1, read.Version);
        Assert.Equal(new FlowState(1, FlowStatus.Started), read.Payload);

        Assert.Equal(2, updated.Version);
        Assert.Equal(_now, updated.CreatedAt);
        Assert.Equal(_now.AddMinutes(5), updated.UpdatedAt);
        Assert.Equal(new FlowState(2, FlowStatus.Continued), updated.Payload);
    }

    [Fact]
    public async Task CompareAndSwapAsync_WithConcurrentWriters_OneWins()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var clock = new FakeTimeProvider(_now);

        await using var database = await fixture.CreateDatabaseAsync(ct);
        await using var dataSource = NpgsqlDataSource.Create(database.ConnectionString);

        var repository = new ConversationStateRepository(dataSource, clock);
        var key = new ConversationStateKey(
            _bot,
            _user,
            new ChatId(-1001),
            ConversationStateName.Checkout);

        var initial = await repository.UpsertAsync(
            key,
            new FlowState(0, FlowStatus.Started),
            ct);

        var tasks = Enumerable.Range(0, 16)
            .Select(index => repository.CompareAndSwapAsync(
                key,
                initial.Version,
                new FlowState(index + 1, FlowStatus.Continued),
                    ct));

        // Act
        var results = await Task.WhenAll(tasks);

        // Assert
        var winner = Assert.Single(results, static result => result.Updated);
        var winnerState = winner.State;

        Assert.NotNull(winnerState);
        Assert.Equal(2, winnerState.Version);

        var stored = await repository.FindAsync(key, ct);

        Assert.NotNull(stored);
        Assert.Equal(2, stored.Version);
        Assert.Equal(winnerState.Payload, stored.Payload);
        Assert.Equal(15, results.Count(static result => !result.Updated));
    }

    [Fact]
    public async Task ParallelFlows_UseDistinctStateKeysAndDeleteIndependently()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var clock = new FakeTimeProvider(_now);

        await using var database = await fixture.CreateDatabaseAsync(ct);
        await using var dataSource = NpgsqlDataSource.Create(database.ConnectionString);

        var repository = new ConversationStateRepository(dataSource, clock);
        var onboarding = new ConversationStateKey(
            _bot,
            _user,
            new ChatId(-1001),
            ConversationStateName.Onboarding);

        var checkout = new ConversationStateKey(
            _bot,
            _user,
            new ChatId(-1001),
            ConversationStateName.Checkout);

        // Act
        await repository.UpsertAsync(
            onboarding,
            new FlowState(1, FlowStatus.Started),
            ct);

        await repository.UpsertAsync(
            checkout,
            new FlowState(1, FlowStatus.Continued),
            ct);

        var deleted = await repository.DeleteAsync(onboarding, ct);
        var deletedAgain = await repository.DeleteAsync(onboarding, ct);

        var onboardingState = await repository.FindAsync(
            onboarding,
            ct);

        var checkoutState = await repository.FindAsync(
            checkout,
            ct);

        // Assert
        Assert.True(deleted);
        Assert.False(deletedAgain);
        Assert.Null(onboardingState);
        Assert.NotNull(checkoutState);
        Assert.Equal(FlowStatus.Continued, checkoutState.Payload.Status);
    }

    [Fact]
    public async Task ChatScoping_ZeroChatIdIsUserGlobal()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var clock = new FakeTimeProvider(_now);

        await using var database = await fixture.CreateDatabaseAsync(ct);
        await using var dataSource = NpgsqlDataSource.Create(database.ConnectionString);

        var repository = new ConversationStateRepository(dataSource, clock);
        var userGlobal = new ConversationStateKey(
            _bot,
            _user,
            null,
            ConversationStateName.Profile);

        var chatScoped = new ConversationStateKey(
            _bot,
            _user,
            new ChatId(-1001),
            ConversationStateName.Profile);

        var otherChat = new ConversationStateKey(
            _bot,
            _user,
            new ChatId(-1002),
            ConversationStateName.Profile);

        // Act
        await repository.UpsertAsync(
            userGlobal,
            new FlowState(1, FlowStatus.Profile),
            ct);

        await repository.UpsertAsync(
            chatScoped,
            new FlowState(1, FlowStatus.Started),
            ct);

        await repository.UpsertAsync(
            otherChat,
            new FlowState(1, FlowStatus.Continued),
            ct);

        var globalState = await repository.FindAsync(
            userGlobal,
            ct);

        var chatState = await repository.FindAsync(
            chatScoped,
            ct);

        var otherChatState = await repository.FindAsync(
            otherChat,
            ct);

        // Assert
        Assert.NotNull(globalState);
        Assert.NotNull(chatState);
        Assert.NotNull(otherChatState);
        Assert.Equal(FlowStatus.Profile, globalState.Payload.Status);
        Assert.Equal(FlowStatus.Started, chatState.Payload.Status);
        Assert.Equal(FlowStatus.Continued, otherChatState.Payload.Status);
    }

    [Fact]
    public async Task PurgeAsync_RemovesOnlyStatesOlderThanCutoff()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var clock = new FakeTimeProvider(_now);

        await using var database = await fixture.CreateDatabaseAsync(ct);
        await using var dataSource = NpgsqlDataSource.Create(database.ConnectionString);

        var repository = new ConversationStateRepository(dataSource, clock);
        var oldKey = new ConversationStateKey(_bot, _user, new ChatId(-1001), new ConversationStateName("old"));
        var newKey = new ConversationStateKey(_bot, _user, new ChatId(-1001), new ConversationStateName("new"));

        await repository.UpsertAsync(
            oldKey,
            new FlowState(1, FlowStatus.Cancelled),
            ct);

        clock.Advance(TimeSpan.FromMinutes(10));

        await repository.UpsertAsync(
            newKey,
            new FlowState(1, FlowStatus.Continued),
            ct);

        // Act
        var purged = await repository.PurgeAsync(_now.AddMinutes(5), ct);

        // Assert
        Assert.Equal(1, purged);

        var oldExists = await repository.ExistsAsync(oldKey, ct);
        var newExists = await repository.ExistsAsync(newKey, ct);

        Assert.False(oldExists);
        Assert.True(newExists);
    }

    [Fact]
    public async Task RawOverloads_UseJsonDocumentPayloads()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var clock = new FakeTimeProvider(_now);

        await using var database = await fixture.CreateDatabaseAsync(ct);
        await using var dataSource = NpgsqlDataSource.Create(database.ConnectionString);

        var repository = new ConversationStateRepository(dataSource, clock);
        var key = new ConversationStateKey(_bot, _user, new ChatId(-1001), new ConversationStateName("raw"));

        using var first = JsonDocument.Parse("{\"step\":1,\"status\":\"started\"}");
        using var second = JsonDocument.Parse("{\"step\":2,\"status\":\"continued\"}");

        // Act
        using var created = await repository.UpsertRawAsync(key, first, ct);
        using var read = await repository.FindRawAsync(key, ct);
        var update = await repository.CompareAndSwapRawAsync(key, created.Version, second, ct);

        using var swapped = update.State;

        // Assert
        Assert.True(update.Updated);
        Assert.Equal(1, created.Version);
        Assert.Equal(_now, created.CreatedAt);
        Assert.Equal(_now, created.UpdatedAt);
        Assert.NotNull(read);
        Assert.Equal(1, read.Version);
        Assert.Equal(_now, read.CreatedAt);
        Assert.Equal(_now, read.UpdatedAt);
        Assert.Equal(1, read.Payload.RootElement.GetProperty("step").GetInt32());
        Assert.Equal("started", read.Payload.RootElement.GetProperty("status").GetString());
        Assert.NotNull(swapped);
        Assert.Equal(2, swapped.Version);
        Assert.Equal(_now, swapped.CreatedAt);
        Assert.Equal(_now, swapped.UpdatedAt);
        Assert.Equal(2, swapped.Payload.RootElement.GetProperty("step").GetInt32());
    }

    [Fact]
    public async Task Operations_WithCanceledToken_Throw()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var clock = new FakeTimeProvider(_now);

        await using var database = await fixture.CreateDatabaseAsync(ct);
        await using var dataSource = NpgsqlDataSource.Create(database.ConnectionString);

        var repository = new ConversationStateRepository(dataSource, clock);
        var key = new ConversationStateKey(_bot, _user, new ChatId(-1001), new ConversationStateName("canceled"));

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => repository.FindAsync(
            key,
            cts.Token));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => repository.UpsertAsync(
            key,
            new FlowState(1, FlowStatus.Cancelled),
            cts.Token));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => repository.DeleteAsync(key, cts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => repository.PurgeAsync(_now, cts.Token));
    }
}
