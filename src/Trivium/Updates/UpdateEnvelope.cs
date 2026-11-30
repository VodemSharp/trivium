using Telegram.Bot.Types;
using Trivium.Exceptions;
using Trivium.Identifiers;

namespace Trivium.Updates;

/// <summary>
/// A Telegram update with the framework's resolved identity, kind, actor and chat.
/// </summary>
public sealed class UpdateEnvelope
{
    private UpdateEnvelope(
        BotId botId,
        UpdateId updateId,
        Update update,
        UpdateKind kind,
        Actor? actor,
        Chat? chat,
        DateTimeOffset receivedAt,
        UpdateSource source,
        string? rawJson)
    {
        BotId = botId;
        UpdateId = updateId;
        Update = update;
        Kind = kind;
        Actor = actor;
        Chat = chat;
        ReceivedAt = receivedAt;
        Source = source;
        RawJson = rawJson;
    }

    /// <summary>Gets the bot that received the update.</summary>
    public BotId BotId { get; }

    /// <summary>Gets the Telegram update identifier, which is scoped per bot.</summary>
    public UpdateId UpdateId { get; }

    /// <summary>Gets the raw Telegram update.</summary>
    public Update Update { get; }

    /// <summary>Gets the resolved update kind.</summary>
    public UpdateKind Kind { get; }

    /// <summary>Gets the entity that caused the update, when the update carries one.</summary>
    public Actor? Actor { get; }

    /// <summary>Gets the chat the update belongs to, when the update carries one.</summary>
    public Chat? Chat { get; }

    /// <summary>Gets the instant at which Trivium received the update.</summary>
    public DateTimeOffset ReceivedAt { get; }

    /// <summary>Gets the transport that delivered the update.</summary>
    public UpdateSource Source { get; }

    /// <summary>Gets the raw JSON payload when the transport captured it; otherwise <see langword="null"/>.</summary>
    public string? RawJson { get; }

    /// <summary>
    /// Creates an envelope from a Telegram update and resolves its kind, actor and chat.
    /// </summary>
    /// <param name="botId">The bot that received the update.</param>
    /// <param name="update">The Telegram update.</param>
    /// <param name="source">The transport that delivered the update.</param>
    /// <param name="receivedAt">The instant at which the update was received.</param>
    /// <param name="rawJson">The raw JSON payload when the transport captured it.</param>
    /// <returns>The resolved envelope.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="update"/> is <see langword="null"/>.</exception>
    /// <exception cref="MalformedUpdateException">
    /// Thrown when the update's declared kind does not match its payload, carries an invalid identifier, or carries an
    /// actor that contradicts the Bot API contract.
    /// </exception>
    public static UpdateEnvelope Create(
        BotId botId,
        Update update,
        UpdateSource source,
        DateTimeOffset receivedAt,
        string? rawJson = null)
    {
        ArgumentNullException.ThrowIfNull(update);

        var kind = update.Type.ToUpdateKind();
        var resolution = UpdateResolver.Resolve(update, kind);
        var updateId = UpdateResolver.ResolveUpdateId(update);

        return new UpdateEnvelope(
            botId,
            updateId,
            update,
            kind,
            resolution.Actor,
            resolution.Chat,
            receivedAt,
            source,
            rawJson);
    }
}
