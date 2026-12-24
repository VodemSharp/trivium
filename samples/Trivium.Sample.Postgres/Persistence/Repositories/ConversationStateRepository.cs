using System.Text.Json;
using Dapper;
using Npgsql;
using Trivium.Sample.Postgres.Persistence.Models;
using Trivium.Sample.Postgres.ValueObjects;

namespace Trivium.Sample.Postgres.Persistence.Repositories;

/// <summary>
/// Application-owned conversation state over PostgreSQL. Every write increments <c>version</c>; compare-and-swap
/// reports a version conflict through its update result. Timestamps come from <see cref="TimeProvider"/>.
/// </summary>
public sealed class ConversationStateRepository
{
    private const string SelectStateSql = """
        SELECT CAST(payload AS text) AS "Payload",
               version AS "Version",
               created_at AS "CreatedAt",
               updated_at AS "UpdatedAt"
        FROM app.conversation_states
        WHERE bot_id = @BotId AND user_id = @UserId AND chat_id = @ChatId AND state_key = @StateKey
        """;

    private const string ExistsStateSql = """
        SELECT EXISTS (
            SELECT 1
            FROM app.conversation_states
            WHERE bot_id = @BotId AND user_id = @UserId AND chat_id = @ChatId AND state_key = @StateKey
        )
        """;

    private const string InsertStateSql = """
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
        """;

    private const string UpdateStateSql = """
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
        """;

    private const string DeleteStateSql = """
        DELETE FROM app.conversation_states
        WHERE bot_id = @BotId AND user_id = @UserId AND chat_id = @ChatId AND state_key = @StateKey
        """;

    private const string PurgeSql = """
        DELETE FROM app.conversation_states
        WHERE updated_at < @Before
        """;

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

    /// <summary>Finds one typed state, or <see langword="null"/> when the flow does not exist.</summary>
    /// <param name="key">The state key.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The state, or <see langword="null"/>.</returns>
    public async Task<ConversationState<FlowState>?> FindAsync(
        ConversationStateKey key,
        CancellationToken ct)
    {
        var row = await FindRowAsync(key, ct);

        return row is null ? null : ToState(row);
    }

    /// <summary>Finds one state with its raw <see cref="JsonDocument"/> payload.</summary>
    /// <param name="key">The state key.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The state, or <see langword="null"/>.</returns>
    public async Task<RawConversationState?> FindRawAsync(ConversationStateKey key, CancellationToken ct)
    {
        var row = await FindRowAsync(key, ct);

        return row is null ? null : ToRawState(row);
    }

    /// <summary>Returns whether the flow exists.</summary>
    /// <param name="key">The state key.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns><see langword="true"/> when the state exists.</returns>
    public async Task<bool> ExistsAsync(ConversationStateKey key, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var parameters = CreateKeyParameters(key);

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(
            ExistsStateSql,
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
        var json = JsonSerializer.Serialize(payload);
        var row = await UpsertRowAsync(key, json, ct);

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

        var json = payload.RootElement.GetRawText();
        var row = await UpsertRowAsync(key, json, ct);

        return ToRawState(row);
    }

    /// <summary>Updates a state only when its current version equals <paramref name="expectedVersion"/>.</summary>
    /// <param name="key">The state key.</param>
    /// <param name="expectedVersion">The version the caller expects.</param>
    /// <param name="payload">The new payload.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The update result; <c>Updated</c> is false when another writer changed it first.</returns>
    public async Task<UpdateResult<ConversationState<FlowState>>> CompareAndSwapAsync(
        ConversationStateKey key,
        long expectedVersion,
        FlowState payload,
        CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(payload);
        var row = await CompareAndSwapRowAsync(key, expectedVersion, json, ct);

        if (row is null)
        {
            return new UpdateResult<ConversationState<FlowState>>(Updated: false, State: null);
        }

        var state = ToState(row);

        return new UpdateResult<ConversationState<FlowState>>(Updated: true, State: state);
    }

    /// <summary>Compare-and-swap with a raw <see cref="JsonDocument"/> payload.</summary>
    /// <param name="key">The state key.</param>
    /// <param name="expectedVersion">The version the caller expects.</param>
    /// <param name="payload">The new raw payload.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The update result; <c>Updated</c> is false when another writer changed it first.</returns>
    public async Task<UpdateResult<RawConversationState>> CompareAndSwapRawAsync(
        ConversationStateKey key,
        long expectedVersion,
        JsonDocument payload,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(payload);

        var json = payload.RootElement.GetRawText();
        var row = await CompareAndSwapRowAsync(key, expectedVersion, json, ct);

        if (row is null)
        {
            return new UpdateResult<RawConversationState>(Updated: false, State: null);
        }

        var state = ToRawState(row);

        return new UpdateResult<RawConversationState>(Updated: true, State: state);
    }

    /// <summary>Deletes a state.</summary>
    /// <param name="key">The state key.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns><see langword="true"/> when a state was deleted.</returns>
    public async Task<bool> DeleteAsync(ConversationStateKey key, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var parameters = CreateKeyParameters(key);

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(
            DeleteStateSql,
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
            PurgeSql,
            parameters,
            cancellationToken: ct);

        var affected = await connection.ExecuteAsync(command);

        return affected;
    }

    private async Task<ConversationStateRow?> FindRowAsync(ConversationStateKey key, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var parameters = CreateKeyParameters(key);

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(
            SelectStateSql,
            parameters,
            cancellationToken: ct);

        var row = await connection.QuerySingleOrDefaultAsync<ConversationStateRow>(command);

        return row;
    }

    private async Task<ConversationStateRow> UpsertRowAsync(
        ConversationStateKey key,
        string json,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var now = _timeProvider.GetUtcNow();
        var parameters = CreateWriteParameters(key, json, now);

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(
            InsertStateSql,
            parameters,
            cancellationToken: ct);

        var row = await connection.QuerySingleAsync<ConversationStateRow>(command);

        return row;
    }

    private async Task<ConversationStateRow?> CompareAndSwapRowAsync(
        ConversationStateKey key,
        long expectedVersion,
        string json,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var now = _timeProvider.GetUtcNow();
        var parameters = CreateWriteParameters(key, json, now);
        parameters.Add("ExpectedVersion", expectedVersion);

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(
            UpdateStateSql,
            parameters,
            cancellationToken: ct);

        var row = await connection.QuerySingleOrDefaultAsync<ConversationStateRow>(command);

        return row;
    }

    private static DynamicParameters CreateKeyParameters(ConversationStateKey key)
    {
        var parameters = new DynamicParameters();
        parameters.Add("BotId", key.BotId.Value);
        parameters.Add("UserId", key.UserId.Value);
        parameters.Add("ChatId", key.ChatId?.Value ?? 0);
        parameters.Add("StateKey", key.StateKey.Value);

        return parameters;
    }

    private static DynamicParameters CreateWriteParameters(
        ConversationStateKey key,
        string json,
        DateTimeOffset now)
    {
        var parameters = CreateKeyParameters(key);
        parameters.Add("Payload", json);
        parameters.Add("Now", now);

        return parameters;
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

    /// <summary>The outcome of a compare-and-swap state update.</summary>
    /// <typeparam name="TState">The state snapshot type.</typeparam>
    /// <param name="Updated">Whether the expected version matched and the write was applied.</param>
    /// <param name="State">The updated state when <paramref name="Updated"/> is true; otherwise null.</param>
    public readonly record struct UpdateResult<TState>(bool Updated, TState? State)
        where TState : class;
}
