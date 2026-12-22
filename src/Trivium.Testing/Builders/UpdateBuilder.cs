using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.Payments;

namespace Trivium.Testing.Builders;

/// <summary>
/// Creates Telegram updates for tests without a real Bot API connection.
/// </summary>
public static class UpdateBuilder
{
    private static readonly DateTime _timestamp = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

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
        var message = CreateChannelMessagePayload(text, channelId, messageId);

        return new Update
        {
            Id = updateId,
            ChannelPost = message
        };
    }

    /// <summary>Creates an edited channel post update whose actor is the channel.</summary>
    /// <param name="text">The edited post text.</param>
    /// <param name="channelId">The channel identifier.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <param name="messageId">The message identifier.</param>
    /// <returns>An update with <see cref="UpdateType.EditedChannelPost"/>.</returns>
    public static Update CreateEditedChannelPost(
        string text = "edited post",
        long channelId = -1001,
        int updateId = 1,
        int messageId = 1)
    {
        var message = CreateChannelMessagePayload(text, channelId, messageId);

        return new Update
        {
            Id = updateId,
            EditedChannelPost = message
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

    /// <summary>Creates a chosen inline result update.</summary>
    /// <param name="resultId">The selected result identifier.</param>
    /// <param name="query">The query that produced the result.</param>
    /// <param name="userId">The user who chose the result.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.ChosenInlineResult"/>.</returns>
    public static Update CreateChosenInlineResult(
        string resultId = "result",
        string query = "query",
        long userId = 1,
        int updateId = 1)
    {
        var chosen = new ChosenInlineResult
        {
            ResultId = resultId,
            From = CreateUser(userId),
            Query = query,
            InlineMessageId = "inline-message"
        };

        return new Update
        {
            Id = updateId,
            ChosenInlineResult = chosen
        };
    }

    /// <summary>Creates a shipping query update with a complete shipping address.</summary>
    /// <param name="invoicePayload">The invoice payload the query carries.</param>
    /// <param name="userId">The user who submitted the query.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.ShippingQuery"/>.</returns>
    public static Update CreateShippingQuery(
        string invoicePayload = "payload",
        long userId = 1,
        int updateId = 1)
    {
        var shipping = new ShippingQuery
        {
            Id = "shipping",
            From = CreateUser(userId),
            InvoicePayload = invoicePayload,
            ShippingAddress = new ShippingAddress
            {
                CountryCode = "US",
                State = "CA",
                City = "San Francisco",
                StreetLine1 = "1 Main St",
                StreetLine2 = string.Empty,
                PostCode = "94105"
            }
        };

        return new Update
        {
            Id = updateId,
            ShippingQuery = shipping
        };
    }

    /// <summary>Creates a pre-checkout query update.</summary>
    /// <param name="invoicePayload">The invoice payload the query carries.</param>
    /// <param name="currency">The ISO currency code.</param>
    /// <param name="totalAmount">The total amount in the smallest currency unit.</param>
    /// <param name="userId">The user who submitted the query.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.PreCheckoutQuery"/>.</returns>
    public static Update CreatePreCheckoutQuery(
        string invoicePayload = "payload",
        string currency = "USD",
        int totalAmount = 100,
        long userId = 1,
        int updateId = 1)
    {
        var checkout = new PreCheckoutQuery
        {
            Id = "checkout",
            From = CreateUser(userId),
            Currency = currency,
            TotalAmount = totalAmount,
            InvoicePayload = invoicePayload,
            OrderInfo = new OrderInfo()
        };

        return new Update
        {
            Id = updateId,
            PreCheckoutQuery = checkout
        };
    }

    /// <summary>Creates a poll state update with two text options.</summary>
    /// <param name="question">The poll question.</param>
    /// <param name="isClosed">Whether the poll is closed.</param>
    /// <param name="allowsMultipleAnswers">Whether voters may pick several options.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.Poll"/>.</returns>
    public static Update CreatePoll(
        string question = "Question?",
        bool isClosed = false,
        bool allowsMultipleAnswers = false,
        int updateId = 1)
    {
        var poll = new Poll
        {
            Id = "poll",
            Question = question,
            Options =
            [
                new PollOption
                {
                    PersistentId = "yes",
                    Text = "Yes",
                    VoterCount = 1
                },
                new PollOption
                {
                    PersistentId = "no",
                    Text = "No",
                    VoterCount = 0
                }
            ],
            TotalVoterCount = 1,
            IsClosed = isClosed,
            IsAnonymous = true,
            Type = PollType.Regular,
            AllowsMultipleAnswers = allowsMultipleAnswers,
            AllowsRevoting = true,
            Description = "Choose one option."
        };

        return new Update
        {
            Id = updateId,
            Poll = poll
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

    /// <summary>Creates a chat member update where a user joins a supergroup.</summary>
    /// <param name="chatId">The group chat identifier.</param>
    /// <param name="userId">The member's user identifier.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.ChatMember"/>.</returns>
    public static Update CreateChatMember(
        long chatId = -1001,
        long userId = 1,
        int updateId = 1)
    {
        var user = CreateUser(userId);

        return new Update
        {
            Id = updateId,
            ChatMember = CreateChatMemberUpdated(chatId, user)
        };
    }

    /// <summary>Creates an update for the bot's own chat membership.</summary>
    /// <param name="chatId">The group chat identifier.</param>
    /// <param name="userId">The bot's user identifier.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.MyChatMember"/>.</returns>
    public static Update CreateMyChatMember(
        long chatId = -1001,
        long userId = 1,
        int updateId = 1)
    {
        var user = CreateUser(userId, isBot: true);

        return new Update
        {
            Id = updateId,
            MyChatMember = CreateChatMemberUpdated(chatId, user)
        };
    }

    /// <summary>Creates a chat join request update.</summary>
    /// <param name="chatId">The group chat identifier.</param>
    /// <param name="userId">The applicant's user identifier.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.ChatJoinRequest"/>.</returns>
    public static Update CreateChatJoinRequest(
        long chatId = -1001,
        long userId = 1,
        int updateId = 1)
    {
        var request = new ChatJoinRequest
        {
            Chat = CreateGroupChat(chatId),
            From = CreateUser(userId),
            UserChatId = userId,
            Date = _timestamp,
            Bio = "I would like to join.",
            QueryId = "query"
        };

        return new Update
        {
            Id = updateId,
            ChatJoinRequest = request
        };
    }

    /// <summary>Creates a business connection update.</summary>
    /// <param name="userId">The owner's user identifier.</param>
    /// <param name="isEnabled">Whether the connection is enabled.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.BusinessConnection"/>.</returns>
    public static Update CreateBusinessConnection(
        long userId = 1,
        bool isEnabled = true,
        int updateId = 1)
    {
        var connection = new BusinessConnection
        {
            Id = "business",
            User = CreateUser(userId),
            UserChatId = userId,
            Date = _timestamp,
            IsEnabled = isEnabled
        };

        return new Update
        {
            Id = updateId,
            BusinessConnection = connection
        };
    }

    /// <summary>Creates a business message update.</summary>
    /// <param name="text">The message text.</param>
    /// <param name="chatId">The chat identifier.</param>
    /// <param name="userId">The sender's user identifier.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <param name="messageId">The message identifier.</param>
    /// <returns>An update with <see cref="UpdateType.BusinessMessage"/>.</returns>
    public static Update CreateBusinessMessage(
        string text = "/start",
        long chatId = 1,
        long userId = 1,
        int updateId = 1,
        int messageId = 1)
    {
        var message = CreateMessagePayload(text, chatId, userId, messageId);

        message.BusinessConnectionId = "business";

        return new Update
        {
            Id = updateId,
            BusinessMessage = message
        };
    }

    /// <summary>Creates an edited business message update.</summary>
    /// <param name="text">The message text.</param>
    /// <param name="chatId">The chat identifier.</param>
    /// <param name="userId">The sender's user identifier.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <param name="messageId">The message identifier.</param>
    /// <returns>An update with <see cref="UpdateType.EditedBusinessMessage"/>.</returns>
    public static Update CreateEditedBusinessMessage(
        string text = "/start",
        long chatId = 1,
        long userId = 1,
        int updateId = 1,
        int messageId = 1)
    {
        var message = CreateMessagePayload(text, chatId, userId, messageId);

        message.BusinessConnectionId = "business";

        return new Update
        {
            Id = updateId,
            EditedBusinessMessage = message
        };
    }

    /// <summary>Creates a deleted business messages update.</summary>
    /// <param name="chatId">The chat identifier.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.DeletedBusinessMessages"/>.</returns>
    public static Update CreateDeletedBusinessMessages(
        long chatId = 1,
        int updateId = 1)
    {
        var deleted = new BusinessMessagesDeleted
        {
            BusinessConnectionId = "business",
            Chat = CreatePrivateChat(chatId),
            MessageIds = [1, 2]
        };

        return new Update
        {
            Id = updateId,
            DeletedBusinessMessages = deleted
        };
    }

    /// <summary>Creates a message reaction update that replaces a reaction.</summary>
    /// <param name="chatId">The group chat identifier.</param>
    /// <param name="messageId">The message identifier.</param>
    /// <param name="userId">The user who reacted.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.MessageReaction"/>.</returns>
    public static Update CreateMessageReaction(
        long chatId = -1001,
        int messageId = 1,
        long userId = 1,
        int updateId = 1)
    {
        var reaction = new MessageReactionUpdated
        {
            Chat = CreateGroupChat(chatId),
            MessageId = messageId,
            User = CreateUser(userId),
            Date = _timestamp,
            OldReaction = [CreateEmojiReaction("👀")],
            NewReaction = [CreateEmojiReaction("👍")]
        };

        return new Update
        {
            Id = updateId,
            MessageReaction = reaction
        };
    }

    /// <summary>Creates a message reaction count update.</summary>
    /// <param name="chatId">The group chat identifier.</param>
    /// <param name="messageId">The message identifier.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.MessageReactionCount"/>.</returns>
    public static Update CreateMessageReactionCount(
        long chatId = -1001,
        int messageId = 1,
        int updateId = 1)
    {
        var counts = new MessageReactionCountUpdated
        {
            Chat = CreateGroupChat(chatId),
            MessageId = messageId,
            Date = _timestamp,
            Reactions =
            [
                new ReactionCount
                {
                    Type = CreateEmojiReaction("👍"),
                    TotalCount = 3
                }
            ]
        };

        return new Update
        {
            Id = updateId,
            MessageReactionCount = counts
        };
    }

    /// <summary>Creates a chat boost update.</summary>
    /// <param name="chatId">The group chat identifier.</param>
    /// <param name="userId">The user who boosted the chat.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.ChatBoost"/>.</returns>
    public static Update CreateChatBoost(
        long chatId = -1001,
        long userId = 1,
        int updateId = 1)
    {
        var boost = new ChatBoostUpdated
        {
            Chat = CreateGroupChat(chatId),
            Boost = new ChatBoost
            {
                BoostId = "boost",
                AddDate = _timestamp,
                ExpirationDate = _timestamp.AddDays(30),
                Source = new ChatBoostSourcePremium
                {
                    User = CreateUser(userId)
                }
            }
        };

        return new Update
        {
            Id = updateId,
            ChatBoost = boost
        };
    }

    /// <summary>Creates a removed chat boost update.</summary>
    /// <param name="chatId">The group chat identifier.</param>
    /// <param name="userId">The user who boosted the chat.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.RemovedChatBoost"/>.</returns>
    public static Update CreateRemovedChatBoost(
        long chatId = -1001,
        long userId = 1,
        int updateId = 1)
    {
        var removed = new ChatBoostRemoved
        {
            Chat = CreateGroupChat(chatId),
            BoostId = "boost",
            RemoveDate = _timestamp,
            Source = new ChatBoostSourcePremium
            {
                User = CreateUser(userId)
            }
        };

        return new Update
        {
            Id = updateId,
            RemovedChatBoost = removed
        };
    }

    /// <summary>Creates a purchased paid media update.</summary>
    /// <param name="userId">The buyer's user identifier.</param>
    /// <param name="payload">The paid media payload.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.PurchasedPaidMedia"/>.</returns>
    public static Update CreatePurchasedPaidMedia(
        long userId = 1,
        string payload = "payload",
        int updateId = 1)
    {
        var purchased = new PaidMediaPurchased
        {
            From = CreateUser(userId),
            PaidMediaPayload = payload
        };

        return new Update
        {
            Id = updateId,
            PurchasedPaidMedia = purchased
        };
    }

    /// <summary>Creates a guest message update whose actor is the guest caller.</summary>
    /// <param name="text">The message text.</param>
    /// <param name="chatId">The chat identifier.</param>
    /// <param name="userId">The sender's user identifier.</param>
    /// <param name="guestUserId">The guest caller's user identifier.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <param name="messageId">The message identifier.</param>
    /// <returns>An update with <see cref="UpdateType.GuestMessage"/>.</returns>
    public static Update CreateGuestMessage(
        string text = "/start",
        long chatId = -1001,
        long userId = 1,
        long guestUserId = 2,
        int updateId = 1,
        int messageId = 1)
    {
        var message = new Message
        {
            Id = messageId,
            Chat = CreateGroupChat(chatId),
            From = CreateUser(userId),
            Date = _timestamp,
            Text = text,
            GuestBotCallerUser = CreateUser(guestUserId, isBot: true),
            GuestQueryId = "guest-query"
        };

        return new Update
        {
            Id = updateId,
            GuestMessage = message
        };
    }

    /// <summary>Creates a managed bot update.</summary>
    /// <param name="userId">The owner's user identifier.</param>
    /// <param name="botUserId">The managed bot's user identifier.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.ManagedBot"/>.</returns>
    public static Update CreateManagedBot(
        long userId = 1,
        long botUserId = 2,
        int updateId = 1)
    {
        var managed = new ManagedBotUpdated
        {
            User = CreateUser(userId),
            Bot = CreateUser(botUserId, isBot: true)
        };

        return new Update
        {
            Id = updateId,
            ManagedBot = managed
        };
    }

    /// <summary>Creates a bot subscription update.</summary>
    /// <param name="userId">The subscriber's user identifier.</param>
    /// <param name="state">The subscription state.</param>
    /// <param name="invoicePayload">The invoice payload.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.Subscription"/>.</returns>
    public static Update CreateSubscription(
        long userId = 1,
        string state = "active",
        string invoicePayload = "payload",
        int updateId = 1)
    {
        var subscription = new BotSubscriptionUpdated
        {
            User = CreateUser(userId),
            State = state,
            InvoicePayload = invoicePayload
        };

        return new Update
        {
            Id = updateId,
            Subscription = subscription
        };
    }

    /// <summary>Creates a stopped message generation update.</summary>
    /// <param name="chatId">The group chat identifier.</param>
    /// <param name="draftId">The draft identifier.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.StoppedMessageGeneration"/>.</returns>
    public static Update CreateStoppedMessageGeneration(
        long chatId = -1001,
        long draftId = 1,
        int updateId = 1)
    {
        var stopped = new MessageGenerationStopped
        {
            Chat = CreateGroupChat(chatId),
            MessageThreadId = 7,
            DraftId = draftId
        };

        return new Update
        {
            Id = updateId,
            StoppedMessageGeneration = stopped
        };
    }

    /// <summary>Creates a query update from an HTML widget in a private-chat message.</summary>
    /// <param name="data">The query data sent by the widget.</param>
    /// <param name="chatId">The chat identifier of the message that contains the widget.</param>
    /// <param name="userId">The user who sent the query.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <param name="messageId">The message identifier that contains the widget.</param>
    /// <returns>An update with <see cref="UpdateType.WidgetQuery"/>.</returns>
    public static Update CreateWidgetQuery(
        string data = "widget:select:option",
        long chatId = 1,
        long userId = 1,
        int updateId = 1,
        int messageId = 1)
    {
        var query = new WidgetQuery
        {
            Id = "widget-query",
            From = CreateUser(userId),
            Chat = CreatePrivateChat(chatId),
            MessageId = messageId,
            ChatInstance = "chat-instance",
            Type = new WidgetQueryTypeData(),
            Data = data
        };

        return new Update
        {
            Id = updateId,
            WidgetQuery = query
        };
    }

    /// <summary>Creates a query update from a forwarded shared widget.</summary>
    /// <param name="data">The query data sent by the widget.</param>
    /// <param name="userId">The user who sent the query.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <param name="widgetId">The shared widget identifier.</param>
    /// <returns>An update with <see cref="UpdateType.SharedWidgetQuery"/>.</returns>
    public static Update CreateSharedWidgetQuery(
        string data = "refresh",
        long userId = 1,
        int updateId = 1,
        string widgetId = "shared-widget")
    {
        var query = new SharedWidgetQuery
        {
            Id = "shared-widget-query",
            From = CreateUser(userId),
            Type = new WidgetQueryTypeData(),
            Data = data,
            WidgetId = widgetId
        };

        return new Update
        {
            Id = updateId,
            SharedWidgetQuery = query
        };
    }

    /// <summary>Creates an update with no recognized payload.</summary>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>An update with <see cref="UpdateType.Unknown"/>.</returns>
    public static Update CreateUnknown(int updateId = 1)
    {
        return new Update
        {
            Id = updateId
        };
    }

    private static ChatMemberUpdated CreateChatMemberUpdated(long chatId, User user)
    {
        return new ChatMemberUpdated
        {
            Chat = CreateGroupChat(chatId),
            From = user,
            Date = _timestamp,
            OldChatMember = new ChatMemberLeft
            {
                User = user
            },
            NewChatMember = new ChatMemberMember
            {
                User = user
            },
            ViaJoinRequest = true
        };
    }

    private static Message CreateChannelMessagePayload(string text, long channelId, int messageId)
    {
        var channel = new Chat
        {
            Id = channelId,
            Type = ChatType.Channel,
            Title = "Test channel"
        };

        return new Message
        {
            Id = messageId,
            Chat = channel,
            SenderChat = channel,
            Date = _timestamp,
            Text = text
        };
    }

    private static Message CreateMessagePayload(string text, long chatId, long userId, int messageId)
    {
        return new Message
        {
            Id = messageId,
            Chat = CreatePrivateChat(chatId),
            From = CreateUser(userId),
            Date = _timestamp,
            Text = text
        };
    }

    private static Chat CreatePrivateChat(long chatId)
    {
        return new Chat
        {
            Id = chatId,
            Type = ChatType.Private,
            FirstName = "Tester"
        };
    }

    private static Chat CreateGroupChat(long chatId)
    {
        return new Chat
        {
            Id = chatId,
            Type = ChatType.Supergroup,
            Title = "Test group"
        };
    }

    private static User CreateUser(long userId, bool isBot = false)
    {
        return new User
        {
            Id = userId,
            FirstName = "Tester",
            IsBot = isBot
        };
    }

    private static ReactionTypeEmoji CreateEmojiReaction(string emoji)
    {
        return new ReactionTypeEmoji
        {
            Emoji = emoji
        };
    }
}
