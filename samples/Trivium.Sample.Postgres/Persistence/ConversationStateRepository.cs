using System.Text.Json;
using Dapper;
using Npgsql;
using Trivium.Sample.Postgres.Models;

namespace Trivium.Sample.Postgres.Persistence;

/// <summary>
/// Application-owned conversation state over PostgreSQL. Every write increments <c>version</c>; compare-and-swap
/// returns <see langword="null"/> when another writer won. Timestamps come from <see cref="TimeProvider"/>.
/// </summary>
public sealed class ConversationStateRepository
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly TimeProvider _timeProvider;

    /// <summary>Initializes the repository.</summary>
    /// <param name="dataSource">The PostgreSQL data source.</param>
    /// <param name="timeProvider">The clock used for <c>created_at</c> and <c>updated_at</c>.</param>
    public ConversationStateRepository(NpgsqlDataSource dataSource, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(dataSource);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _dataSource = dataSource;
        _timeProvider = timeProvider;
    }

    /// <summary>Gets one typed state, or <see langword="null"/> when the flow does not exist.</summary>
    /// <param name="key">The state key.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The state, or <see langword="null"/>.</returns>
    public async Task<ConversationState<FlowState>?> GetAsync(
        ConversationStateKey key,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var parameters = new
        {
            BotId = key.BotId.Value,
            UserId = key.UserId.Value,
            key.ChatId,
            StateKey = key.StateKey.Value
        };

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(
            """
            SELECT CAST(payload AS text) AS "Payload",
                   version AS "Version",
                   created_at AS "CreatedAt",
                   updated_at AS "UpdatedAt"
            FROM app.conversation_states
            WHERE bot_id = @BotId AND user_id = @UserId AND chat_id = @ChatId AND state_key = @StateKey
            """,
            parameters,
            cancellationToken: ct);

        var row = await connection.QuerySingleOrDefaultAsync<ConversationStateRow>(command);

        return row is null ? null : ToState(row);
    }

    /// <summary>Gets one state with its raw <see cref="JsonDocument"/> payload.</summary>
    /// <param name="key">The state key.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The state, or <see langword="null"/>.</returns>
    public async Task<RawConversationState?> GetRawAsync(ConversationStateKey key, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var parameters = new
        {
            BotId = key.BotId.Value,
            UserId = key.UserId.Value,
            key.ChatId,
            StateKey = key.StateKey.Value
        };

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(
            """
            SELECT CAST(payload AS text) AS "Payload",
                   version AS "Version",
                   created_at AS "CreatedAt",
                   updated_at AS "UpdatedAt"
            FROM app.conversation_states
            WHERE bot_id = @BotId AND user_id = @UserId AND chat_id = @ChatId AND state_key = @StateKey
            """,
            parameters,
            cancellationToken: ct);

        var row = await connection.QuerySingleOrDefaultAsync<ConversationStateRow>(command);

        return row is null ? null : ToRawState(row);
    }

    /// <summary>Returns whether the flow exists.</summary>
    /// <param name="key">The state key.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns><see langword="true"/> when the state exists.</returns>
    public async Task<bool> ExistsAsync(ConversationStateKey key, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var parameters = new
        {
            BotId = key.BotId.Value,
            UserId = key.UserId.Value,
            key.ChatId,
            StateKey = key.StateKey.Value
        };

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(
            """
            SELECT EXISTS (
                SELECT 1
                FROM app.conversation_states
                WHERE bot_id = @BotId AND user_id = @UserId AND chat_id = @ChatId AND state_key = @StateKey
            )
            """,
            parameters,
            cancellationToken: ct);

        var exists = await connection.ExecuteScalarAsync<bool>(command);

        return exists;
    }

    /// <summary>Inserts a state or replaces an existing one, incrementing its version.</summary>
    /// <param name="key">The state key.</param>
    /// <param name="payload">The new payload.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The stored state after the write.</returns>
    public async Task<ConversationState<FlowState>> UpsertAsync(
        ConversationStateKey key,
        FlowState payload,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var json = JsonSerializer.Serialize(payload);
        var now = _timeProvider.GetUtcNow();

        var parameters = new
        {
            BotId = key.BotId.Value,
            UserId = key.UserId.Value,
            key.ChatId,
            StateKey = key.StateKey.Value,
            Payload = json,
            Now = now
        };

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(
            """
            INSERT INTO app.conversation_states AS state
                (bot_id, user_id, chat_id, state_key, payload, version, created_at, updated_at)
            VALUES
                (@BotId, @UserId, @ChatId, @StateKey, CAST(@Payload AS jsonb), 1, @Now, @Now)
            ON CONFLICT (bot_id, user_id, chat_id, state_key)
            DO UPDATE SET
                payload = EXCLUDED.payload,
                version = state.version + 1,
                updated_at = EXCLUDED.updated_at
            RETURNING CAST(payload AS text) AS "Payload",
                      version AS "Version",
                      created_at AS "CreatedAt",
                      updated_at AS "UpdatedAt"
            """,
            parameters,
            cancellationToken: ct);

        var row = await connection.QuerySingleAsync<ConversationStateRow>(command);

        return ToState(row);
    }

    /// <summary>Inserts or replaces a state using a raw <see cref="JsonDocument"/> payload.</summary>
    /// <param name="key">The state key.</param>
    /// <param name="payload">The raw payload.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The stored state after the write.</returns>
    public async Task<RawConversationState> UpsertRawAsync(
        ConversationStateKey key,
        JsonDocument payload,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(payload);
        ct.ThrowIfCancellationRequested();

        var json = payload.RootElement.GetRawText();
        var now = _timeProvider.GetUtcNow();

        var parameters = new
        {
            BotId = key.BotId.Value,
            UserId = key.UserId.Value,
            key.ChatId,
            StateKey = key.StateKey.Value,
            Payload = json,
            Now = now
        };

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(
            """
            INSERT INTO app.conversation_states AS state
                (bot_id, user_id, chat_id, state_key, payload, version, created_at, updated_at)
            VALUES
                (@BotId, @UserId, @ChatId, @StateKey, CAST(@Payload AS jsonb), 1, @Now, @Now)
            ON CONFLICT (bot_id, user_id, chat_id, state_key)
            DO UPDATE SET
                payload = EXCLUDED.payload,
                version = state.version + 1,
                updated_at = EXCLUDED.updated_at
            RETURNING CAST(payload AS text) AS "Payload",
                      version AS "Version",
                      created_at AS "CreatedAt",
                      updated_at AS "UpdatedAt"
            """,
            parameters,
            cancellationToken: ct);

        var row = await connection.QuerySingleAsync<ConversationStateRow>(command);

        return ToRawState(row);
    }

    /// <summary>Updates a state only when its current version equals <paramref name="expectedVersion"/>.</summary>
    /// <param name="key">The state key.</param>
    /// <param name="expectedVersion">The version the caller expects.</param>
    /// <param name="payload">The new payload.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The updated state, or <see langword="null"/> when another writer changed it first.</returns>
    public async Task<ConversationState<FlowState>?> TryCompareAndSwapAsync(
        ConversationStateKey key,
        long expectedVersion,
        FlowState payload,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var json = JsonSerializer.Serialize(payload);
        var now = _timeProvider.GetUtcNow();

        var parameters = new
        {
            BotId = key.BotId.Value,
            UserId = key.UserId.Value,
            key.ChatId,
            StateKey = key.StateKey.Value,
            ExpectedVersion = expectedVersion,
            Payload = json,
            Now = now
        };

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(
            """
            UPDATE app.conversation_states AS state
            SET payload = CAST(@Payload AS jsonb),
                version = state.version + 1,
                updated_at = @Now
            WHERE state.bot_id = @BotId
              AND state.user_id = @UserId
              AND state.chat_id = @ChatId
              AND state.state_key = @StateKey
              AND state.version = @ExpectedVersion
            RETURNING CAST(payload AS text) AS "Payload",
                      version AS "Version",
                      created_at AS "CreatedAt",
                      updated_at AS "UpdatedAt"
            """,
            parameters,
            cancellationToken: ct);

        var row = await connection.QuerySingleOrDefaultAsync<ConversationStateRow>(command);

        return row is null ? null : ToState(row);
    }

    /// <summary>Compare-and-swap with a raw <see cref="JsonDocument"/> payload.</summary>
    /// <param name="key">The state key.</param>
    /// <param name="expectedVersion">The version the caller expects.</param>
    /// <param name="payload">The new raw payload.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The updated state, or <see langword="null"/> when another writer changed it first.</returns>
    public async Task<RawConversationState?> TryCompareAndSwapRawAsync(
        ConversationStateKey key,
        long expectedVersion,
        JsonDocument payload,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(payload);
        ct.ThrowIfCancellationRequested();

        var json = payload.RootElement.GetRawText();
        var now = _timeProvider.GetUtcNow();

        var parameters = new
        {
            BotId = key.BotId.Value,
            UserId = key.UserId.Value,
            key.ChatId,
            StateKey = key.StateKey.Value,
            ExpectedVersion = expectedVersion,
            Payload = json,
            Now = now
        };

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(
            """
            UPDATE app.conversation_states AS state
            SET payload = CAST(@Payload AS jsonb),
                version = state.version + 1,
                updated_at = @Now
            WHERE state.bot_id = @BotId
              AND state.user_id = @UserId
              AND state.chat_id = @ChatId
              AND state.state_key = @StateKey
              AND state.version = @ExpectedVersion
            RETURNING CAST(payload AS text) AS "Payload",
                      version AS "Version",
                      created_at AS "CreatedAt",
                      updated_at AS "UpdatedAt"
            """,
            parameters,
            cancellationToken: ct);

        var row = await connection.QuerySingleOrDefaultAsync<ConversationStateRow>(command);

        return row is null ? null : ToRawState(row);
    }

    /// <summary>Deletes a state.</summary>
    /// <param name="key">The state key.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns><see langword="true"/> when a state was deleted.</returns>
    public async Task<bool> DeleteAsync(ConversationStateKey key, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var parameters = new
        {
            BotId = key.BotId.Value,
            UserId = key.UserId.Value,
            key.ChatId,
            StateKey = key.StateKey.Value
        };

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(
            """
            DELETE FROM app.conversation_states
            WHERE bot_id = @BotId AND user_id = @UserId AND chat_id = @ChatId AND state_key = @StateKey
            """,
            parameters,
            cancellationToken: ct);

        var affected = await connection.ExecuteAsync(command);

        return affected > 0;
    }

    /// <summary>Deletes every state last updated before <paramref name="olderThan"/>.</summary>
    /// <param name="olderThan">The exclusive cutoff.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The number of deleted states.</returns>
    public async Task<int> PurgeAsync(DateTimeOffset olderThan, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var parameters = new
        {
            Before = olderThan
        };

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(
            """
            DELETE FROM app.conversation_states
            WHERE updated_at < @Before
            """,
            parameters,
            cancellationToken: ct);

        var affected = await connection.ExecuteAsync(command);

        return affected;
    }

    private static ConversationState<FlowState> ToState(ConversationStateRow row)
    {
        var payload = JsonSerializer.Deserialize<FlowState>(row.Payload)
                      ?? throw new InvalidOperationException("The stored conversation state payload is null.");

        return new ConversationState<FlowState>(payload, row.Version, row.CreatedAt, row.UpdatedAt);
    }

    private static RawConversationState ToRawState(ConversationStateRow row)
    {
        var payload = JsonDocument.Parse(row.Payload);

        return new RawConversationState(payload, row.Version, row.CreatedAt, row.UpdatedAt);
    }
}
