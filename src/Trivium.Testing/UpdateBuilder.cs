using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace Trivium.Testing;

/// <summary>
/// Creates Telegram updates for tests without a real Bot API connection.
/// </summary>
public static class UpdateBuilder
{
    /// <summary>Creates a new message update with a text payload.</summary>
    /// <param name="text">The message text.</param>
    /// <param name="chatId">The chat identifier.</param>
    /// <param name="userId">The sender's user identifier.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <param name="messageId">The message identifier.</param>
    /// <returns>An update with <see cref="UpdateType.Message"/>.</returns>
    public static Update CreateMessage(
        string text = "/start",
        long chatId = 1,
        long userId = 1,
        int updateId = 1,
        int messageId = 1)
    {
        var message = CreateMessagePayload(text, chatId, userId, messageId);

        return new Update
        {
            Id = updateId,
            Message = message
        };
    }

    /// <summary>Creates an edited message update.</summary>
    /// <param name="text">The message text.</param>
    /// <param name="chatId">The chat identifier.</param>
    /// <param name="userId">The sender's user identifier.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <param name="messageId">The message identifier.</param>
    /// <returns>An update with <see cref="UpdateType.EditedMessage"/>.</returns>
    public static Update CreateEditedMessage(
        string text = "/start",
        long chatId = 1,
        long userId = 1,
        int updateId = 1,
        int messageId = 1)
    {
        var message = CreateMessagePayload(text, chatId, userId, messageId);

        return new Update
        {
            Id = updateId,
            EditedMessage = message
        };
    }

    /// <summary>Creates a channel post update whose actor is the channel.</summary>
    /// <param name="text">The post text.</param>
    /// <param name="channelId">The channel identifier.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <param name="messageId">The message identifier.</param>
    /// <returns>An update with <see cref="UpdateType.ChannelPost"/>.</returns>
    public static Update CreateChannelPost(
        string text = "post",
        long channelId = -1001,
        int updateId = 1,
        int messageId = 1)
    {
        var channel = new Chat
        {
            Id = channelId,
            Type = ChatType.Channel,
            Title = "Test channel"
        };

        var message = new Message
        {
            Id = messageId,
            Chat = channel,
            SenderChat = channel,
            Text = text
        };

        return new Update
        {
            Id = updateId,
            ChannelPost = message
        };
    }

    /// <summary>Creates a callback query update that carries a message and therefore a chat.</summary>
    /// <param name="data">The callback data.</param>
    /// <param name="chatId">The chat identifier of the message.</param>
    /// <param name="userId">The user who pressed the button.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.CallbackQuery"/>.</returns>
    public static Update CreateCallbackQuery(
        string data = "menu",
        long chatId = 1,
        long userId = 1,
        int updateId = 1)
    {
        var message = CreateMessagePayload("menu", chatId, userId, 1);
        var callback = new CallbackQuery
        {
            Id = "callback",
            From = CreateUser(userId),
            Message = message,
            Data = data
        };

        return new Update
        {
            Id = updateId,
            CallbackQuery = callback
        };
    }

    /// <summary>Creates an inline query update. Inline queries have no chat.</summary>
    /// <param name="query">The inline query text.</param>
    /// <param name="userId">The user who issued the query.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.InlineQuery"/>.</returns>
    public static Update CreateInlineQuery(
        string query = "query",
        long userId = 1,
        int updateId = 1)
    {
        var inline = new InlineQuery
        {
            Id = "inline",
            From = CreateUser(userId),
            Query = query,
            Offset = string.Empty
        };

        return new Update
        {
            Id = updateId,
            InlineQuery = inline
        };
    }

    /// <summary>Creates a poll answer update.</summary>
    /// <param name="userId">The user who answered the poll.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.PollAnswer"/>.</returns>
    public static Update CreatePollAnswer(
        long userId = 1,
        int updateId = 1)
    {
        var answer = new PollAnswer
        {
            PollId = "poll",
            User = CreateUser(userId),
            OptionIds = [0]
        };

        return new Update
        {
            Id = updateId,
            PollAnswer = answer
        };
    }

    private static Message CreateMessagePayload(string text, long chatId, long userId, int messageId)
    {
        return new Message
        {
            Id = messageId,
            Chat = new Chat
            {
                Id = chatId,
                Type = ChatType.Private,
                FirstName = "Tester"
            },
            From = CreateUser(userId),
            Text = text
        };
    }

    private static User CreateUser(long userId)
    {
        return new User
        {
            Id = userId,
            FirstName = "Tester",
            IsBot = false
        };
    }
}
