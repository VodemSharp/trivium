using System.Globalization;
using Telegram.Bot.Types;
using Trivium.Exceptions;
using ChatId = Trivium.Identifiers.ChatId;

namespace Trivium.Updates;

/// <summary>
/// A chat that caused an update, such as a channel or an anonymous group administrator.
/// </summary>
public sealed class ChatActor : Actor
{
    internal ChatActor(ChatId chatId, Chat chat)
    {
        ArgumentNullException.ThrowIfNull(chat);

        if (chatId.Value != chat.Id)
        {
            throw new MalformedUpdateException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The chat actor id {chatId.Value} does not match the payload id {chat.Id}."));
        }

        ChatId = chatId;
        Chat = chat;
    }

    /// <inheritdoc />
    public override ActorKind Kind => ActorKind.Chat;

    /// <summary>Gets the acting chat's identifier.</summary>
    public ChatId ChatId { get; }

    /// <summary>Gets the acting chat.</summary>
    public Chat Chat { get; }
}
