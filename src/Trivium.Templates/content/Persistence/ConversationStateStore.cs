using Dapper;
using Npgsql;

namespace Trivium.Bot.Template.Persistence;

/// <summary>
/// Application-owned conversation state over PostgreSQL. Every write increments <c>version</c> and timestamps come
/// from <see cref="TimeProvider"/>.
/// </summary>
public sealed class ConversationStateStore(NpgsqlDataSource dataSource, TimeProvider timeProvider)
{
    /// <summary>Gets one state, or <see langword="null"/> when the flow does not exist.</summary>
    public async Task<ConversationState?> GetAsync(ConversationStateKey key, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var parameters = new
        {
            BotId = key.BotId.Value,
            UserId = key.UserId.Value,
            key.ChatId,
            key.StateKey
        };

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(
            """
            SELECT payload AS "Payload",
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

    /// <summary>Inserts a state or replaces an existing one, incrementing its version.</summary>
    public async Task<ConversationState> UpsertAsync(
        ConversationStateKey key,
        string payload,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(payload);
        ct.ThrowIfCancellationRequested();

        var now = timeProvider.GetUtcNow();
        var parameters = new
        {
            BotId = key.BotId.Value,
            UserId = key.UserId.Value,
            key.ChatId,
            key.StateKey,
            Payload = payload,
            Now = now
        };

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var command = new CommandDefinition(
            """
            INSERT INTO app.conversation_states AS state
                (bot_id, user_id, chat_id, state_key, payload, version, created_at, updated_at)
            VALUES
                (@BotId, @UserId, @ChatId, @StateKey, @Payload, 1, @Now, @Now)
            ON CONFLICT (bot_id, user_id, chat_id, state_key)
            DO UPDATE SET
                payload = EXCLUDED.payload,
                version = state.version + 1,
                updated_at = EXCLUDED.updated_at
            RETURNING payload AS "Payload",
                      version AS "Version",
                      created_at AS "CreatedAt",
                      updated_at AS "UpdatedAt"
            """,
            parameters,
            cancellationToken: ct);

        var row = await connection.QuerySingleAsync<ConversationStateRow>(command);

        return ToState(row);
    }

    /// <summary>Deletes a state.</summary>
    public async Task<bool> DeleteAsync(ConversationStateKey key, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var parameters = new
        {
            BotId = key.BotId.Value,
            UserId = key.UserId.Value,
            key.ChatId,
            key.StateKey
        };

        await using var connection = await dataSource.OpenConnectionAsync(ct);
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
    public async Task<int> PurgeAsync(DateTimeOffset olderThan, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var parameters = new
        {
            Before = olderThan
        };

        await using var connection = await dataSource.OpenConnectionAsync(ct);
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

    private static ConversationState ToState(ConversationStateRow row)
    {
        return new ConversationState(row.Payload, row.Version, row.CreatedAt, row.UpdatedAt);
    }
}
